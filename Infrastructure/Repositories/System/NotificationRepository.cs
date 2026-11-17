using Application.Common.Constants;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class NotificationRepository : BaseRepository<Notification>, INotificationRepository
{
    private readonly IDbContextResolver _resolver;

    public NotificationRepository(IDbContextResolver resolver) : base(resolver)
    {
        _resolver = resolver;
    }

    public async Task<List<Notification>> GetUnreadByUserId(ulong userId, CancellationToken cancellationToken = default)
    {
        var context = _resolver.Resolve<Notification>();

        return await context.Set<Notification>()
            .Where(n => n.RecipientId == userId && !n.IsRead)
            .OrderByDescending(n => n.CreatedAt)             
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Notification>> GetCursorSliceByUserIdAsync(
        ulong userId,
        bool? isRead,
        DateTime? cursorCreatedAt,
        ulong? cursorId,
        int size,
        CancellationToken cancellationToken = default)
    {
        var context = _resolver.Resolve<Notification>();
        var normalizedSize = size is < 1 or > AppConstants.MaxPageSize
            ? AppConstants.DefaultPageSize
            : size;

        var query = context.Set<Notification>()
            .AsNoTracking()
            .Include(n => n.Creator)
                .ThenInclude(c => c!.UserRoles)
                    .ThenInclude(ur => ur.Role)
            .Where(n => n.RecipientId == userId
                        && (!isRead.HasValue || n.IsRead == isRead.Value));

        if (cursorCreatedAt.HasValue && cursorId.HasValue)
        {
            var createdAt = cursorCreatedAt.Value;
            var id = cursorId.Value;

            query = query.Where(n =>
                (n.CreatedAt ?? DateTime.MinValue) < createdAt
                || ((n.CreatedAt ?? DateTime.MinValue) == createdAt && n.Id < id));
        }

        return await query
            .OrderByDescending(n => n.CreatedAt ?? DateTime.MinValue)
            .ThenByDescending(n => n.Id)
            .Take(normalizedSize + 1)
            .ToListAsync(cancellationToken);
    }
    public async Task<int> MarkAllAsReadAsync(ulong userId, CancellationToken cancellationToken)
    {
        var context = _resolver.Resolve<Notification>();

        return await context.Set<Notification>()
            .Where(n => n.RecipientId == userId && !n.IsRead)
            .ExecuteUpdateAsync(s => s.SetProperty(b => b.IsRead, true), cancellationToken);
    }
}
