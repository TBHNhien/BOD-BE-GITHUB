using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface INotificationRepository : IBaseRepository<Notification>
{
    public Task<List<Notification>> GetUnreadByUserId(ulong userId, CancellationToken cancellationToken = default);
    public Task<List<Notification>> GetCursorSliceByUserIdAsync(
        ulong userId,
        bool? isRead,
        DateTime? cursorCreatedAt,
        ulong? cursorId,
        int size,
        CancellationToken cancellationToken = default);
    Task<int> MarkAllAsReadAsync(ulong userId, CancellationToken ct);
}
