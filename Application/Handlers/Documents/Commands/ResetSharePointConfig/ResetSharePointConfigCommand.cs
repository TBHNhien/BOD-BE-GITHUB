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
        await syncSettingRepository.DeleteAllAsync(cancellationToken);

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
        var effective = await sharePointClient.GetEffectiveTargetAsync(cancellationToken);
        var isConfigured = await sharePointClient.IsConfiguredAsync(cancellationToken);

        return AppResponse<SharePointConfigResponse>.Success(
            new SharePointConfigResponse
            {
                Enabled = config.Enabled,
                IsConfigured = isConfigured,
                Source = effective?.Source ?? "NONE",
                SharePointUrl = effective?.SharePointUrl,
                SiteHostname = effective?.SiteHostname,
                SitePath = effective?.SitePath,
                DriveName = effective?.DriveName,
                RootFolderPath = effective?.RootFolderPath,
                CronExpression = config.CronExpression,
                TimeZoneId = config.TimeZoneId,
                WebhookEnabled = config.WebhookEnabled,
                UpdatedAt = effective?.UpdatedAt,
                UpdatedByUserId = effective?.UpdatedByUserId
            },
            MessageConstants.MessageResponse.Success);
    }
}
