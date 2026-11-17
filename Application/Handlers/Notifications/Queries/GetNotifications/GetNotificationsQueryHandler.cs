using System.Net;
using System.Text;
using System.Text.Json;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using Microsoft.Extensions.Localization;

namespace Application.Handlers.Notifications.Queries.GetNotifications;

public class GetNotificationsQueryHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService,
    IStringLocalizer<Application.Common.Resources.Notifications> localizer
) : IRequestHandler<GetNotificationsQuery, AppResponse<NotificationSliceResponse>>
{
    private const string InvalidCursorMessage = "Invalid cursor.";
    private const string SystemCreatorName = "Hệ thống";

    public async Task<AppResponse<NotificationSliceResponse>> Handle(
        GetNotificationsQuery request,
        CancellationToken cancellationToken)
    {
        var userId = currentUserService.UserId;
        if (!userId.HasValue)
        {
            return AppResponse<NotificationSliceResponse>.Fail(
                statusCode: HttpStatusCode.Unauthorized);
        }

        if (!TryDecodeCursor(request.Cursor, out var cursor))
        {
            return AppResponse<NotificationSliceResponse>.Fail(
                message: InvalidCursorMessage,
                statusCode: HttpStatusCode.BadRequest);
        }

        var dbNotifications = await notificationRepository.GetCursorSliceByUserIdAsync(
            userId: userId.Value,
            isRead: request.IsRead,
            cursorCreatedAt: cursor?.CreatedAt,
            cursorId: cursor?.Id,
            size: request.Size,
            cancellationToken: cancellationToken);

        var hasNext = dbNotifications.Count > request.Size;
        var items = dbNotifications
            .Take(request.Size)
            .Select(MapNotification)
            .ToList();

        if (items.Any())
        {
            foreach (var item in items)
            {
                item.Title = localizer[item.Title ?? string.Empty];
                item.Message = TranslateMessage(item.Message);
            }
        }

        var nextCursor = hasNext && items.Count > 0
            ? EncodeCursor(items[^1].CreatedAt ?? DateTime.MinValue, items[^1].Id)
            : null; 

        return AppResponse<NotificationSliceResponse>.Success(new NotificationSliceResponse
        {
            Items = items,
            HasNext = hasNext,
            NextCursor = nextCursor
        });
    }

    private string TranslateMessage(string rawMessage)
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

            return localizer[key, paramsDict.Values.ToArray()];
        }
        catch
        {
            return localizer[key];
        }
    }

    private NotificationsResponse MapNotification(Notification notification)
    {
        return new NotificationsResponse
        {
            Id = notification.Id,
            RecipientId = notification.RecipientId ?? 0,
            CreatorId = notification.CreatorId,
            CreatorName = notification.Creator != null
                ? $"{notification.Creator.LastName} {notification.Creator.FirstName}".Trim()
                : SystemCreatorName,
            CreatorRole = notification.Creator != null
                ? notification.Creator.UserRoles.Select(ur => ur.Role.Name).FirstOrDefault()
                : string.Empty,
            Title = notification.Title,
            Message = notification.Message,
            Type = notification.Type,
            TargetUrl = notification.TargetUrl,
            IsRead = notification.IsRead,
            CreatedAt = notification.CreatedAt
        };
    }

    private static string EncodeCursor(DateTime createdAt, ulong id)
    {
        var payload = new NotificationCursorPayload
        {
            CreatedAt = createdAt.Kind == DateTimeKind.Unspecified
                ? DateTime.SpecifyKind(createdAt, DateTimeKind.Utc)
                : createdAt.ToUniversalTime(),
            Id = id
        };

        var json = JsonSerializer.Serialize(payload);
        return Convert.ToBase64String(Encoding.UTF8.GetBytes(json));
    }

    private static bool TryDecodeCursor(string? cursor, out NotificationCursorPayload? payload)
    {
        payload = null;

        if (string.IsNullOrWhiteSpace(cursor))
        {
            return true;
        }

        try
        {
            var bytes = Convert.FromBase64String(cursor);
            var json = Encoding.UTF8.GetString(bytes);
            payload = JsonSerializer.Deserialize<NotificationCursorPayload>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

            if (payload == null || payload.Id == 0)
            {
                return false;
            }

            payload.CreatedAt = payload.CreatedAt.Kind switch
            {
                DateTimeKind.Utc => payload.CreatedAt,
                DateTimeKind.Unspecified => DateTime.SpecifyKind(payload.CreatedAt, DateTimeKind.Utc),
                _ => payload.CreatedAt.ToUniversalTime()
            };

            return true;
        }
        catch
        {
            return false;
        }
    }

    private sealed class NotificationCursorPayload
    {
        public DateTime CreatedAt { get; set; }
        public ulong Id { get; set; }
    }
}
