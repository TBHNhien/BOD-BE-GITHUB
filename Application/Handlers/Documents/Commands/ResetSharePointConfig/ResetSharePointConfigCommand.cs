using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Documents.Commands.ResetSharePointConfig;

public record ResetSharePointConfigCommand : IRequest<AppResponse<SharePointConfigResponse>>;

public class ResetSharePointConfigCommandHandler(
    ISharePointSyncSettingRepository syncSettingRepository,
    ISharePointDocumentClient sharePointClient,
    IOptions<SharePointSyncConfig> options,
    ILogger<ResetSharePointConfigCommandHandler> logger)
    : IRequestHandler<ResetSharePointConfigCommand, AppResponse<SharePointConfigResponse>>
{
    public async Task<AppResponse<SharePointConfigResponse>> Handle(
        ResetSharePointConfigCommand request,
        CancellationToken cancellationToken)
    {
        var existing = await syncSettingRepository.GetActiveAsync(asNoTracking: false, cancellationToken);
        if (existing != null && !existing.IsEnabled)
        {
            existing.SharePointUrl = string.Empty;
            existing.SiteHostname = string.Empty;
            existing.SitePath = string.Empty;
            existing.DriveName = "Documents";
            existing.RootFolderPath = null;
            await syncSettingRepository.SaveChangesAsync(cancellationToken);
        }
        else
        {
            await syncSettingRepository.DeleteAllAsync(cancellationToken);
        }

        sharePointClient.InvalidateUserEnabledCache();

        if (await sharePointClient.IsWebhookConfiguredAsync(cancellationToken))
        {
            try
            {
                await sharePointClient.EnsureWebhookSubscriptionAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Reset SharePoint config to default successfully, but failed to refresh webhook subscription immediately.");
            }
        }

        var config = options.Value;
        var userEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        var effective = await sharePointClient.GetEffectiveTargetAsync(cancellationToken);
        var isConfigured = await sharePointClient.IsConfiguredAsync(cancellationToken);

        return AppResponse<SharePointConfigResponse>.Success(
            new SharePointConfigResponse
            {
                Enabled = config.Enabled && userEnabled,
                ServerEnabled = config.Enabled,
                UserEnabled = userEnabled,
                IsConfigured = isConfigured,
                Source = effective?.Source ?? "NONE",
                SharePointUrl = effective?.SharePointUrl,
                SiteHostname = effective?.SiteHostname,
                SitePath = effective?.SitePath,
                DriveName = effective?.DriveName,
                RootFolderPath = effective?.RootFolderPath,
                CronExpression = config.CronExpression,
                TimeZoneId = config.TimeZoneId,
                WebhookEnabled = config.WebhookEnabled && userEnabled,
                UpdatedAt = effective?.UpdatedAt,
                UpdatedByUserId = effective?.UpdatedByUserId
            },
            MessageConstants.MessageResponse.Success);
    }
}
