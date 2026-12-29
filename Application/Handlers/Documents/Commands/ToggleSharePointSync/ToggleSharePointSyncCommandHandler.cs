using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Documents.Commands.ToggleSharePointSync;

public class ToggleSharePointSyncCommandHandler(
    ISharePointSyncSettingRepository syncSettingRepository,
    ISharePointDocumentClient sharePointClient,
    ISharePointDocumentSyncService syncService,
    ISharePointWebhookSyncCoordinator webhookCoordinator,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork,
    IOptions<SharePointSyncConfig> options,
    ILogger<ToggleSharePointSyncCommandHandler> logger)
    : IRequestHandler<ToggleSharePointSyncCommand, AppResponse<SharePointConfigResponse>>
{
    public async Task<AppResponse<SharePointConfigResponse>> Handle(
        ToggleSharePointSyncCommand request,
        CancellationToken cancellationToken)
    {
        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var existing = await syncSettingRepository.GetActiveAsync(asNoTracking: false, ct);
            if (existing != null)
            {
                existing.IsEnabled = request.Enabled;
            }
            else
            {
                syncSettingRepository.Add(new SharePointSyncSetting
                {
                    SharePointUrl = string.Empty,
                    SiteHostname = string.Empty,
                    SitePath = string.Empty,
                    DriveName = "Documents",
                    RootFolderPath = null,
                    IsEnabled = request.Enabled,
                    IsActive = true
                });
            }

            await syncSettingRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        sharePointClient.InvalidateUserEnabledCache();

        DocumentSyncResultDto? syncResult = null;
        string? syncSkippedReason = null;

        if (!request.Enabled)
        {
            webhookCoordinator.ClearPendingNotifications();

            try
            {
                await syncService.CancelRunningSyncAsync(currentUserService.UserId, cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Failed to cancel running SharePoint sync while disabling SharePoint sync.");
            }

            try
            {
                await sharePointClient.DeleteWebhookSubscriptionsAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Disabled SharePoint sync successfully, but failed to delete Microsoft Graph webhook subscription.");
            }
        }
        else
        {
            if (await sharePointClient.IsWebhookConfiguredAsync(cancellationToken))
            {
                try
                {
                    await sharePointClient.EnsureWebhookSubscriptionAsync(cancellationToken);
                }
                catch (Exception ex)
                {
                    logger.LogWarning(ex, "Enabled SharePoint sync successfully, but failed to ensure Microsoft Graph webhook subscription immediately.");
                }
            }

            if (await sharePointClient.IsConfiguredAsync(cancellationToken))
            {
                var syncResponse = await syncService.SyncAsync("MANUAL", currentUserService.UserId, cancellationToken);
                syncResult = syncResponse.Data;
                if (syncResult is null)
                    syncSkippedReason = syncResponse.Message;
            }
            else
            {
                syncSkippedReason = MessageConstants.Document.SharePointNotConfigured;
            }
        }

        var config = options.Value;
        var effective = await sharePointClient.GetEffectiveTargetAsync(cancellationToken);
        var isConfigured = await sharePointClient.IsConfiguredAsync(cancellationToken);

        return AppResponse<SharePointConfigResponse>.Success(
            new SharePointConfigResponse
            {
                Enabled = config.Enabled && request.Enabled,
                ServerEnabled = config.Enabled,
                UserEnabled = request.Enabled,
                IsConfigured = isConfigured,
                Source = effective?.Source ?? "NONE",
                SharePointUrl = effective?.SharePointUrl,
                SiteHostname = effective?.SiteHostname,
                SitePath = effective?.SitePath,
                DriveName = effective?.DriveName,
                RootFolderPath = effective?.RootFolderPath,
                CronExpression = config.CronExpression,
                TimeZoneId = config.TimeZoneId,
                WebhookEnabled = config.WebhookEnabled && request.Enabled,
                UpdatedAt = effective?.UpdatedAt,
                UpdatedByUserId = effective?.UpdatedByUserId,
                SyncResult = syncResult,
                SyncSkippedReason = syncSkippedReason
            },
            MessageConstants.MessageResponse.Success);
    }
}
