using System.ComponentModel;
using Application.Common.Constants;
using Application.Common.Models;
using Domain.Entities.Base;
using MediatR;

namespace Application.Handlers.Notifications.Queries.GetNotifications;

public class GetNotificationsQuery : IRequest<AppResponse<NotificationSliceResponse>>
{
    public bool? IsRead { get; set; }
    public string? Cursor { get; set; }

    [DefaultValue(AppConstants.DefaultPageSize)]
    public int Size { get; set; } = AppConstants.DefaultPageSize;
}

public class NotificationsResponse : ModificationAuditedEntity
{
    public string? CreatorName { get; set; }
    public string? CreatorRole { get; set; }
    public ulong RecipientId { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public string? TargetUrl { get; set; }
    public bool IsRead { get; set; }
}

public class NotificationSliceResponse
{
    public List<NotificationsResponse> Items { get; set; } = [];
    public bool HasNext { get; set; }
    public string? NextCursor { get; set; }
}
