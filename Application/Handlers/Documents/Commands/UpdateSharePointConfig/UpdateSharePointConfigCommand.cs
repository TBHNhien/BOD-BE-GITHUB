using System.Net;
using Application.Common.Configs;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Application.Handlers.Documents.Commands.UpdateSharePointConfig;

public class UpdateSharePointConfigCommand : IRequest<AppResponse<SharePointConfigResponse>>
{
    public string SharePointUrl { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public bool ValidateConnection { get; set; } = true;
    public bool SyncImmediately { get; set; }
}

public class UpdateSharePointConfigCommandValidator : AbstractValidator<UpdateSharePointConfigCommand>
{
    public UpdateSharePointConfigCommandValidator()
    {
        RuleFor(x => x.SharePointUrl)
            .NotEmpty().WithMessage("Vui lòng nhập đường dẫn SharePoint.")
            .MaximumLength(2000).WithMessage("Đường dẫn SharePoint không được vượt quá 2000 ký tự.")
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("SharePointUrl"));
    }
}

public class UpdateSharePointConfigCommandHandler(
    ISharePointSyncSettingRepository syncSettingRepository,
    ISharePointDocumentClient sharePointClient,
    ISharePointDocumentSyncService syncService,
    ICurrentUserService currentUserService,
    IUnitOfWork unitOfWork,
    IOptions<SharePointSyncConfig> options,
    ILogger<UpdateSharePointConfigCommandHandler> logger)
    : IRequestHandler<UpdateSharePointConfigCommand, AppResponse<SharePointConfigResponse>>
{
    public async Task<AppResponse<SharePointConfigResponse>> Handle(
        UpdateSharePointConfigCommand request,
        CancellationToken cancellationToken)
    {
        var config = options.Value;
        var allowedHostname = string.IsNullOrWhiteSpace(config.SiteHostname) ? null : config.SiteHostname.Trim();

        ParsedSharePointTarget parsed;
        if (SharePointUrlParser.IsSharingShortcutUrl(request.SharePointUrl))
        {
            if (!SharePointUrlParser.TryValidateSharePointUri(
                request.SharePointUrl,
                allowedHostname,
                out _,
                out var normalizedSharingUrl,
                out var validationError)
                || normalizedSharingUrl == null)
            {
                return AppResponse<SharePointConfigResponse>.Fail(
                    validationError ?? "Đường dẫn SharePoint không hợp lệ.",
                    statusCode: HttpStatusCode.BadRequest);
            }

            try
            {
                var resolved = await sharePointClient.ResolveSharingUrlAsync(
                    normalizedSharingUrl,
                    allowedHostname,
                    cancellationToken);

                parsed = new ParsedSharePointTarget(
                    SharePointUrl: resolved.SharePointUrl,
                    SiteHostname: resolved.SiteHostname,
                    SitePath: resolved.SitePath,
                    DriveName: resolved.DriveName,
                    RootFolderPath: resolved.RootFolderPath);
            }
            catch (ArgumentException ex)
            {
                return AppResponse<SharePointConfigResponse>.Fail(
                    ex.Message,
                    statusCode: HttpStatusCode.BadRequest);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "Failed to resolve SharePoint sharing URL {SharePointUrl}.",
                    normalizedSharingUrl);

                return AppResponse<SharePointConfigResponse>.Fail(
                    $"Không thể giải mã link chia sẻ SharePoint: {ex.Message}",
                    statusCode: HttpStatusCode.BadGateway);
            }
        }
        else
        {
            if (!SharePointUrlParser.TryParse(request.SharePointUrl, allowedHostname, out var directParsed, out var parseError)
                || directParsed == null)
            {
                return AppResponse<SharePointConfigResponse>.Fail(
                    parseError ?? "Đường dẫn SharePoint không hợp lệ.",
                    statusCode: HttpStatusCode.BadRequest);
            }

            parsed = directParsed;
        }

        if (request.ValidateConnection)
        {
            try
            {
                await sharePointClient.ValidateTargetAsync(
                    parsed.SiteHostname,
                    parsed.SitePath,
                    parsed.DriveName,
                    parsed.RootFolderPath,
                    cancellationToken);
            }
            catch (Exception ex)
            {
                logger.LogWarning(
                    ex,
                    "SharePoint target validation failed for URL {SharePointUrl} (site={SitePath}, drive={DriveName}, root={RootFolderPath}).",
                    parsed.SharePointUrl,
                    parsed.SitePath,
                    parsed.DriveName,
                    parsed.RootFolderPath ?? "/");

                return AppResponse<SharePointConfigResponse>.Fail(
                    $"Không thể kết nối tới thư mục SharePoint: {ex.Message}",
                    statusCode: HttpStatusCode.BadGateway);
            }
        }

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var existing = await syncSettingRepository.GetActiveAsync(asNoTracking: false, ct);
            if (existing != null)
            {
                existing.SharePointUrl = parsed.SharePointUrl;
                existing.SiteHostname = parsed.SiteHostname;
                existing.SitePath = parsed.SitePath;
                existing.DriveName = parsed.DriveName;
                existing.RootFolderPath = parsed.RootFolderPath;
                existing.IsActive = true;
            }
            else
            {
                syncSettingRepository.Add(new SharePointSyncSetting
                {
                    SharePointUrl = parsed.SharePointUrl,
                    SiteHostname = parsed.SiteHostname,
                    SitePath = parsed.SitePath,
                    DriveName = parsed.DriveName,
                    RootFolderPath = parsed.RootFolderPath,
                    IsActive = true
                });
            }

            await syncSettingRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        // Best-effort switch of Microsoft Graph webhook subscription to the newly configured drive.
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
                    "Updated SharePoint config successfully, but failed to refresh webhook subscription immediately.");
            }
        }

        DocumentSyncResultDto? syncResult = null;
        string? syncSkippedReason = null;
        if (request.SyncImmediately)
        {
            var syncResponse = await syncService.SyncAsync("MANUAL", currentUserService.UserId, cancellationToken);
            syncResult = syncResponse.Data;
            if (syncResult is null)
            {
                syncSkippedReason = syncResponse.Message;
            }
        }

        var effective = await sharePointClient.GetEffectiveTargetAsync(cancellationToken);
        var isConfigured = await sharePointClient.IsConfiguredAsync(cancellationToken);
        var userEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);

        return AppResponse<SharePointConfigResponse>.Success(
            new SharePointConfigResponse
            {
                Enabled = config.Enabled && userEnabled,
                ServerEnabled = config.Enabled,
                UserEnabled = userEnabled,
                IsConfigured = isConfigured,
                Source = effective?.Source ?? "DATABASE",
                SharePointUrl = effective?.SharePointUrl ?? parsed.SharePointUrl,
                SiteHostname = effective?.SiteHostname ?? parsed.SiteHostname,
                SitePath = effective?.SitePath ?? parsed.SitePath,
                DriveName = effective?.DriveName ?? parsed.DriveName,
                RootFolderPath = effective?.RootFolderPath ?? parsed.RootFolderPath,
                CronExpression = config.CronExpression,
                TimeZoneId = config.TimeZoneId,
                WebhookEnabled = config.WebhookEnabled && userEnabled,
                UpdatedAt = effective?.UpdatedAt,
                UpdatedByUserId = effective?.UpdatedByUserId,
                SyncResult = syncResult,
                SyncSkippedReason = syncSkippedReason
            },
            MessageConstants.MessageResponse.Success);
    }
}
