using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Documents.Queries.GetSharePointConfig;

public record GetSharePointConfigQuery : IRequest<AppResponse<SharePointConfigResponse>>;

public class GetSharePointConfigQueryHandler(
    ISharePointDocumentClient sharePointClient,
    IOptions<SharePointSyncConfig> options)
    : IRequestHandler<GetSharePointConfigQuery, AppResponse<SharePointConfigResponse>>
{
    public async Task<AppResponse<SharePointConfigResponse>> Handle(
        GetSharePointConfigQuery request,
        CancellationToken cancellationToken)
    {
        var config = options.Value;
        var userEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        var target = await sharePointClient.GetEffectiveTargetAsync(cancellationToken);
        var isConfigured = await sharePointClient.IsConfiguredAsync(cancellationToken);

        var dto = new SharePointConfigResponse
        {
            Enabled = config.Enabled && userEnabled,
            ServerEnabled = config.Enabled,
            UserEnabled = userEnabled,
            IsConfigured = isConfigured,
            Source = target?.Source ?? "NONE",
            SharePointUrl = target?.SharePointUrl,
            SiteHostname = target?.SiteHostname,
            SitePath = target?.SitePath,
            DriveName = target?.DriveName,
            RootFolderPath = target?.RootFolderPath,
            CronExpression = config.CronExpression,
            TimeZoneId = config.TimeZoneId,
            WebhookEnabled = config.WebhookEnabled && userEnabled,
            UpdatedAt = target?.UpdatedAt,
            UpdatedByUserId = target?.UpdatedByUserId
        };

        return AppResponse<SharePointConfigResponse>.Success(dto, MessageConstants.MessageResponse.Success);
    }
}
