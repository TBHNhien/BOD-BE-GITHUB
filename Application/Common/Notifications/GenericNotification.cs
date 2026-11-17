using MediatR;

namespace Application.Common.Notifications;

public class GenericNotification : INotification
{
    public ulong RecipientId { get; set; }
    public ulong? CreatorId { get; set; }
    public string? CreatorName { get; set; }
    public string? CreatorRole { get; set; }
    public string Title { get; set; } = string.Empty;
    public string Message { get; set; } = string.Empty;
    public string Type { get; set; } = "GENERAL";
    public string? TargetUrl { get; set; }
}