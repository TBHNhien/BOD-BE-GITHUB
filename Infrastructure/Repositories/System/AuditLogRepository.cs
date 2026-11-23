using Application.Common.Constants;
using Application.Handlers.AuditLogs.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class AuditLogRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AuditLog>(dbContextResolver), IAuditLogRepository
{
    public async Task<IPaginate<AuditLogChangeSetResponse>> GetPagedChangeSetsAsync(
        AuditLogFilterRequest filter,
        CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();
        using var _ = db.DisableSoftDelete();

        var query = ApplyFilters(db.AuditLogs.AsNoTracking(), filter);

        var grouped = query
            .GroupBy(x => new { x.ChangeSetId, x.EntityTable, x.EntityId, x.Action })
            .Select(g => new
            {
                g.Key.ChangeSetId,
                g.Key.EntityTable,
                g.Key.EntityId,
                g.Key.Action,
                CreatedAt = g.Max(x => x.CreatedAt),
                MaxId = g.Max(x => x.Id)
            });

        var total = await grouped.CountAsync(cancellationToken);
        var totalPages = (int)Math.Ceiling(total / (double)filter.PageSize);

        if (total == 0)
        {
            return new Paginate<AuditLogChangeSetResponse>
            {
                Page = filter.Page,
                Size = filter.PageSize,
                Total = 0,
                TotalPages = 0,
                Items = []
            };
        }

        var ordered = filter.SortAscending
            ? grouped.OrderBy(x => x.CreatedAt).ThenBy(x => x.MaxId)
            : grouped.OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.MaxId);

        var pageKeys = await ordered
            .Skip((filter.Page - 1) * filter.PageSize)
            .Take(filter.PageSize)
            .ToListAsync(cancellationToken);

        var changeSetIds = pageKeys.Select(k => k.ChangeSetId).Distinct().ToList();

        var rows = await db.AuditLogs
            .AsNoTracking()
            .Where(x => changeSetIds.Contains(x.ChangeSetId))
            .OrderBy(x => x.Id)
            .Select(x => new AuditLogRowProjection
            {
                ChangeSetId = x.ChangeSetId,
                Action = x.Action,
                EntityTable = x.EntityTable,
                EntityId = x.EntityId,
                FieldName = x.FieldName,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                CreatedAt = x.CreatedAt,
                CreatorId = x.CreatorId,
                CreatorFirstName = x.Creator != null ? x.Creator.FirstName : null,
                CreatorLastName = x.Creator != null ? x.Creator.LastName : null,
                CreatorUserName = x.Creator != null ? x.Creator.UserName : null,
                CreatorEmail = x.Creator != null ? x.Creator.Email : null,
                IpAddress = x.IpAddress,
                UserAgent = x.UserAgent
            })
            .ToListAsync(cancellationToken);

        var rowsByGroup = rows
            .GroupBy(r => (r.ChangeSetId, r.EntityTable, r.EntityId, r.Action))
            .ToDictionary(g => g.Key, g => g.ToList());

        var items = new List<AuditLogChangeSetResponse>(pageKeys.Count);
        foreach (var key in pageKeys)
        {
            if (!rowsByGroup.TryGetValue((key.ChangeSetId, key.EntityTable, key.EntityId, key.Action), out var groupRows))
                continue;

            var first = groupRows[0];
            items.Add(new AuditLogChangeSetResponse
            {
                ChangeSetId = key.ChangeSetId,
                Action = key.Action,
                EntityTable = key.EntityTable,
                EntityId = key.EntityId,
                CreatedAt = key.CreatedAt ?? first.CreatedAt,
                CreatorId = first.CreatorId,
                CreatorName = first.ResolveCreatorName(),
                CreatorEmail = first.CreatorEmail,
                IpAddress = first.IpAddress,
                UserAgent = first.UserAgent,
                ModifiedFields = groupRows
                    .Where(r => r.FieldName != null || r.OldValue != null || r.NewValue != null)
                    .Select(ToFieldChangeDto)
                    .ToList()
            });
        }

        return new Paginate<AuditLogChangeSetResponse>
        {
            Page = filter.Page,
            Size = filter.PageSize,
            Total = total,
            TotalPages = totalPages,
            Items = items
        };
    }

    public async Task<AuditLogChangeSetDetailResponse?> GetChangeSetDetailAsync(
        Guid changeSetId,
        CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();
        using var _ = db.DisableSoftDelete();

        var rows = await db.AuditLogs
            .AsNoTracking()
            .Where(x => x.ChangeSetId == changeSetId)
            .OrderBy(x => x.Id)
            .Select(x => new AuditLogRowProjection
            {
                ChangeSetId = x.ChangeSetId,
                Action = x.Action,
                EntityTable = x.EntityTable,
                EntityId = x.EntityId,
                FieldName = x.FieldName,
                OldValue = x.OldValue,
                NewValue = x.NewValue,
                CreatedAt = x.CreatedAt,
                CreatorId = x.CreatorId,
                CreatorFirstName = x.Creator != null ? x.Creator.FirstName : null,
                CreatorLastName = x.Creator != null ? x.Creator.LastName : null,
                CreatorUserName = x.Creator != null ? x.Creator.UserName : null,
                CreatorEmail = x.Creator != null ? x.Creator.Email : null,
                IpAddress = x.IpAddress,
                UserAgent = x.UserAgent
            })
            .ToListAsync(cancellationToken);

        if (rows.Count == 0)
            return null;

        var first = rows[0];
        var changes = rows
            .GroupBy(r => (r.EntityTable, r.EntityId, r.Action))
            .Select(g => new AuditLogEntityChangeDto
            {
                EntityTable = g.Key.EntityTable,
                EntityId = g.Key.EntityId,
                Action = g.Key.Action,
                ModifiedFields = g
                    .Where(r => r.FieldName != null || r.OldValue != null || r.NewValue != null)
                    .Select(ToFieldChangeDto)
                    .ToList()
            })
            .ToList();

        return new AuditLogChangeSetDetailResponse
        {
            ChangeSetId = changeSetId,
            CreatedAt = first.CreatedAt,
            CreatorId = first.CreatorId,
            CreatorName = first.ResolveCreatorName(),
            CreatorEmail = first.CreatorEmail,
            IpAddress = first.IpAddress,
            UserAgent = first.UserAgent,
            Changes = changes
        };
    }

    public Task<List<string>> GetDistinctEntityTablesAsync(CancellationToken cancellationToken = default)
    {
        return GetDbContext().AuditLogs
            .AsNoTracking()
            .Select(x => x.EntityTable)
            .Distinct()
            .OrderBy(x => x)
            .ToListAsync(cancellationToken);
    }

    private static IQueryable<AuditLog> ApplyFilters(IQueryable<AuditLog> query, AuditLogFilterRequest filter)
    {
        if (filter.FromDate.HasValue)
            query = query.Where(x => x.CreatedAt >= filter.FromDate.Value);

        if (filter.ToDate.HasValue)
            query = query.Where(x => x.CreatedAt <= filter.ToDate.Value);

        if (string.Equals(filter.Category, AuditLogConstants.Categories.Auth, StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => AuditLogConstants.Actions.Auth.Contains(x.Action));
        else if (string.Equals(filter.Category, AuditLogConstants.Categories.Data, StringComparison.OrdinalIgnoreCase))
            query = query.Where(x => AuditLogConstants.Actions.Data.Contains(x.Action));

        if (filter.Actions is { Length: > 0 })
            query = query.Where(x => filter.Actions.Contains(x.Action));

        if (filter.EntityTables is { Length: > 0 })
            query = query.Where(x => filter.EntityTables.Contains(x.EntityTable));

        if (!string.IsNullOrEmpty(filter.EntityId))
            query = query.Where(x => x.EntityId == filter.EntityId);

        if (!string.IsNullOrEmpty(filter.FieldName))
            query = query.Where(x => x.FieldName == filter.FieldName);

        if (filter.CreatorId.HasValue)
            query = query.Where(x => x.CreatorId == filter.CreatorId.Value);

        if (filter.ChangeSetId.HasValue)
            query = query.Where(x => x.ChangeSetId == filter.ChangeSetId.Value);

        if (!string.IsNullOrEmpty(filter.IpAddress))
        {
            var ipPattern = $"%{EscapeLikePattern(filter.IpAddress)}%";
            query = query.Where(x => x.IpAddress != null && EF.Functions.ILike(x.IpAddress, ipPattern, "\\"));
        }

        if (!string.IsNullOrEmpty(filter.Search))
        {
            var pattern = $"%{EscapeLikePattern(filter.Search)}%";
            query = query.Where(x =>
                EF.Functions.ILike(x.EntityTable, pattern, "\\") ||
                EF.Functions.ILike(x.EntityId, pattern, "\\") ||
                (x.FieldName != null && EF.Functions.ILike(x.FieldName, pattern, "\\")) ||
                (x.OldValue != null && EF.Functions.ILike(x.OldValue, pattern, "\\")) ||
                (x.NewValue != null && EF.Functions.ILike(x.NewValue, pattern, "\\")) ||
                (x.IpAddress != null && EF.Functions.ILike(x.IpAddress, pattern, "\\")) ||
                (x.Creator != null && x.Creator.FirstName != null && EF.Functions.ILike(x.Creator.FirstName, pattern, "\\")) ||
                (x.Creator != null && x.Creator.LastName != null && EF.Functions.ILike(x.Creator.LastName, pattern, "\\")) ||
                (x.Creator != null && EF.Functions.ILike((x.Creator.LastName ?? "") + " " + (x.Creator.FirstName ?? ""), pattern, "\\")) ||
                (x.Creator != null && x.Creator.UserName != null && EF.Functions.ILike(x.Creator.UserName, pattern, "\\")) ||
                (x.Creator != null && x.Creator.Email != null && EF.Functions.ILike(x.Creator.Email, pattern, "\\")));
        }

        return query;
    }

    private static readonly string[] SensitiveFieldParts = ["Password", "Secret", "Hash"];

    private static AuditLogFieldChangeDto ToFieldChangeDto(AuditLogRowProjection row)
    {
        var isSensitive = IsSensitiveField(row.EntityTable, row.FieldName);
        return new AuditLogFieldChangeDto
        {
            FieldName = row.FieldName,
            OldValue = isSensitive && row.OldValue != null ? AuditLogConstants.MaskedValue : row.OldValue,
            NewValue = isSensitive && row.NewValue != null ? AuditLogConstants.MaskedValue : row.NewValue
        };
    }

    private static bool IsSensitiveField(string entityTable, string? fieldName)
    {
        if (string.IsNullOrEmpty(fieldName)) return false;

        if (string.Equals(entityTable, nameof(OtpToken), StringComparison.OrdinalIgnoreCase) &&
            string.Equals(fieldName, nameof(OtpToken.Code), StringComparison.OrdinalIgnoreCase))
            return true;

        return SensitiveFieldParts.Any(part => fieldName.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    private static string EscapeLikePattern(string value) =>
        value
            .Replace("\\", "\\\\", StringComparison.Ordinal)
            .Replace("%", "\\%", StringComparison.Ordinal)
            .Replace("_", "\\_", StringComparison.Ordinal);

    private sealed class AuditLogRowProjection
    {
        public Guid ChangeSetId { get; init; }
        public string Action { get; init; } = string.Empty;
        public string EntityTable { get; init; } = string.Empty;
        public string EntityId { get; init; } = string.Empty;
        public string? FieldName { get; init; }
        public string? OldValue { get; init; }
        public string? NewValue { get; init; }
        public DateTime? CreatedAt { get; init; }
        public ulong? CreatorId { get; init; }
        public string? CreatorFirstName { get; init; }
        public string? CreatorLastName { get; init; }
        public string? CreatorUserName { get; init; }
        public string? CreatorEmail { get; init; }
        public string? IpAddress { get; init; }
        public string? UserAgent { get; init; }

        public string? ResolveCreatorName()
        {
            var fullName = $"{CreatorLastName} {CreatorFirstName}".Trim();
            if (!string.IsNullOrWhiteSpace(fullName)) return fullName;
            return CreatorUserName ?? CreatorEmail;
        }
    }
}
