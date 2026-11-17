using Application.Common.Resources;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging;
using System.Globalization;
using System.Text.Json;

namespace Application.Common.Notifications;

public class GlobalNotificationHandler(
    INotificationRepository notificationRepository,
    INotificationSender notificationSender,
    IUserLanguageService userLanguageService,
    ICurrentUserService currentUserService,
    ILogger<GlobalNotificationHandler> logger,
    IStringLocalizer<Resources.Notifications> localizer 
) : INotificationHandler<GenericNotification>
{
    public async Task Handle(GenericNotification notification, CancellationToken ct)
    {
        var entity = new Notification
        {
            RecipientId = notification.RecipientId,
            CreatorId = notification.CreatorId ?? currentUserService.UserId,
            Title = notification.Title,   
            Message = notification.Message,
            Type = notification.Type,
            TargetUrl = notification.TargetUrl,
            IsRead = false,
            CreatedAt = DateTime.UtcNow
        };

        notificationRepository.Add(entity);
        await notificationRepository.SaveChangesAsync(ct);

        var langCode = userLanguageService.GetLanguage(notification.RecipientId.ToString());
        langCode ??= "vi-VN"; 

        var originalCulture = CultureInfo.CurrentUICulture;
        var originalMainCulture = CultureInfo.CurrentCulture;

        try
        {
            var culture = new CultureInfo(langCode);
            CultureInfo.CurrentUICulture = culture;
            CultureInfo.CurrentCulture = culture;

            string translatedTitle = localizer[notification.Title];
            string translatedMessage = TranslateWithResx(notification.Message);

            await notificationSender.SendToUserAsync(
                notification.RecipientId,
                new
                {
                    id = entity.Id,
                    title = translatedTitle,
                    message = translatedMessage,
                    creatorName = notification.CreatorName,
                    creatorRole = notification.CreatorRole,
                    type = entity.Type,
                    targetUrl = entity.TargetUrl,
                    createdAt = entity.CreatedAt
                }, ct
            );
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "[Notification] ERROR send SignalR to User {UserId}: {Message}",
            notification.RecipientId, ex.Message);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalCulture;
            CultureInfo.CurrentCulture = originalMainCulture;
        }
    }

    private string TranslateWithResx(string rawMessage)
    {
        if (string.IsNullOrEmpty(rawMessage)) return string.Empty;

        if (!rawMessage.Contains('|')) return localizer[rawMessage];

        var parts = rawMessage.Split('|');
        var key = parts[0];
        var jsonParams = parts[1];

        try
        {
            var paramsDict = JsonSerializer.Deserialize<Dictionary<string, string>>(jsonParams);
            if (paramsDict == null || paramsDict.Count == 0) return localizer[key];

            var values = paramsDict.Values.ToArray();
            return localizer[key, values];
        }
        catch (JsonException)
        {
            return localizer[key];
        }
    }
}