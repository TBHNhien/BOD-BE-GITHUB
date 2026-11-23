using Application.Interfaces.Services;
using Domain.Entities.Base;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Infrastructure.Interceptors;

public class AuditSaveChangesInterceptor(
    ICurrentUserService currentUserService,
    ICurrentOperationService currentOperationService,
    IDateTimeService dateTimeService
) : SaveChangesInterceptor
{
    private readonly List<(AuditLog Log, EntityEntry Entry)> _pendingAddedLogs = new();
    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        UpdateEntities(eventData.Context);
        LogAllEntityChanges(eventData.Context);
        HandleHardDeleteCycles(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        UpdateEntities(eventData.Context);
        LogAllEntityChanges(eventData.Context);
        await HandleHardDeleteCyclesAsync(eventData.Context, cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        // Now fill in real EntityIds for Added logs
        if (_pendingAddedLogs.Count > 0 && eventData.Context != null)
        {
            foreach (var (log, entry) in _pendingAddedLogs)
            {
                var primaryKey = entry.Metadata.FindPrimaryKey();

                if (primaryKey == null) continue;

                var keyValues = primaryKey.Properties
                .Select(p =>
                {
                    var val = entry.Property(p.Name).CurrentValue;

                    return val switch
                    {
                        ulong ul => ul.ToString(),
                        long l => l.ToString(),
                        int i => i.ToString(),
                        _ => val?.ToString()
                    };
                })
                .Where(v => !string.IsNullOrEmpty(v));

                log.EntityId = keyValues != null
                    ? string.Join(",", keyValues)
                    : string.Empty;
            }
            _pendingAddedLogs.Clear();
        }

        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pendingAddedLogs.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        var currentUserId = currentUserService.UserId;
        var currentDateTime = dateTimeService.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            // ReSharper disable once MergeIntoPattern
            if (entry.State == EntityState.Deleted && entry.Entity is IDeletionAuditedEntity deleteEntity)
            {
                // 1. Đổi trạng thái từ Deleted -> Modified (để không xóa thật trong DB)
                entry.State = EntityState.Modified;

                // 2. Cập nhật thông tin người xóa
                deleteEntity.DeleterId = currentUserId;
                deleteEntity.DeletedAt = currentDateTime;
            }

            if (
                entry.State == EntityState.Added &&
                (
                    // ReSharper disable once MergeIntoLogicalPattern
                    entry.Entity is ICreationAuditedEntity ||
                    entry.Entity is IModificationAuditedEntity
                )
            )
            {
                var c = (ICreationAuditedEntity)entry.Entity;
                c.CreatorId = currentUserId;
                c.CreatedAt = currentDateTime;
            }

            // ReSharper disable once InvertIf
            if (
                entry.Entity is IModificationAuditedEntity m &&
                (
                    entry.State == EntityState.Added ||
                    entry.State == EntityState.Modified ||
                    entry.HasChangedOwnedEntities()
                )
            )
            {
                m.LastModifierId = currentUserId;
                m.LastModifiedAt = currentDateTime;
            }
        }
    }

    private void LogAllEntityChanges(DbContext? context)
    {
        if (context == null) return;

        var currentUserId = currentUserService.UserId;
        var now = dateTimeService.UtcNow;
        var changeSetId = currentOperationService.ChangeSetId ??= Guid.NewGuid();

        var entries = context.ChangeTracker
            .Entries()
            .Where(e =>
                e.Entity is not AuditLog &&
                e.Entity is not JwtRefreshToken &&
                (e.State == EntityState.Added ||
                 e.State == EntityState.Modified ||
                 e.State == EntityState.Deleted))
            .ToList();

        var handledUserRoleEntries = new HashSet<object>();

        foreach (var entry in entries)
        {
            string action = entry.State switch
            {
                EntityState.Added => "Create",
                EntityState.Deleted => "Delete",
                EntityState.Modified => "Update",
                _ => entry.State.ToString()
            };

            if (entry.Entity is ApplicationUserRole userRole)
            {
                if (handledUserRoleEntries.Contains(entry.Entity))
                    continue;

                string? oldRoleName = null;
                string? newRoleName = null;
                bool shouldLog = false;

                if (entry.State == EntityState.Added)
                {
                    var deleted = context.ChangeTracker.Entries<ApplicationUserRole>()
                        .FirstOrDefault(d =>
                            d.State == EntityState.Deleted &&
                            ((ApplicationUserRole)d.Entity).UserId == userRole.UserId);

                    if (deleted != null)
                    {
                        oldRoleName = context.Set<ApplicationRole>()
                            .FirstOrDefault(r => r.Id == ((ApplicationUserRole)deleted.Entity).RoleId)?.Name;

                        newRoleName = context.Set<ApplicationRole>()
                            .FirstOrDefault(r => r.Id == userRole.RoleId)?.Name;

                        shouldLog = oldRoleName != newRoleName;

                        handledUserRoleEntries.Add(entry.Entity);
                        handledUserRoleEntries.Add(deleted.Entity);
                    }
                    else
                    {
                        newRoleName = context.Set<ApplicationRole>()
                            .FirstOrDefault(r => r.Id == userRole.RoleId)?.Name;

                        shouldLog = newRoleName != null;
                    }
                }
                else if (entry.State == EntityState.Deleted)
                {
                    oldRoleName = context.Set<ApplicationRole>()
                        .FirstOrDefault(r => r.Id == userRole.RoleId)?.Name;

                    shouldLog = oldRoleName != null;
                }

                if (shouldLog)
                {
                    var log = new AuditLog
                    {
                        EntityTable = "UserRole",
                        EntityId = userRole.UserId.ToString(),
                        Action = oldRoleName == null ? "Create"
                                : oldRoleName != null && newRoleName != null ? "Update"
                                : "Delete",
                        FieldName = "Role",
                        OldValue = oldRoleName,
                        NewValue = newRoleName,
                        ChangeSetId = changeSetId,
                        CreatorId = currentUserId,
                        CreatedAt = now
                    };
                    context.Set<AuditLog>().Add(log);
                }

                continue;
            }

            // -------------------
            // Các entity khác dùng logic audit cũ
            var entityName = entry.Metadata.ClrType.Name;
            var primaryKey = entry.Metadata.FindPrimaryKey();
            var keyValues = primaryKey?.Properties
                .Select(p => entry.Property(p.Name).CurrentValue?.ToString())
                .Where(v => v != null);
            var entityId = keyValues != null ? string.Join(",", keyValues) : string.Empty;

            foreach (var property in entry.Properties)
            {
                if (property.Metadata.IsPrimaryKey())
                    continue;

                string? oldValue = null;
                string? newValue = null;
                bool shouldLog = false;

                switch (entry.State)
                {
                    case EntityState.Added:
                        newValue = property.CurrentValue?.ToString();
                        shouldLog = newValue != null;
                        break;

                    case EntityState.Deleted:
                        oldValue = property.OriginalValue?.ToString();
                        shouldLog = oldValue != null;
                        break;

                    case EntityState.Modified:
                        if (property.IsModified)
                        {
                            oldValue = FormatValue(property.OriginalValue);
                            newValue = FormatValue(property.CurrentValue);

                            if (oldValue != newValue)
                            {
                                if (decimal.TryParse(oldValue, System.Globalization.NumberStyles.Any,
                                        System.Globalization.CultureInfo.InvariantCulture, out var oldDecimal) &&
                                    decimal.TryParse(newValue, System.Globalization.NumberStyles.Any,
                                        System.Globalization.CultureInfo.InvariantCulture, out var newDecimal))
                                {
                                    shouldLog = oldDecimal != newDecimal;
                                }
                                else
                                {
                                    shouldLog = true;
                                }
                            }
                        }
                        break;
                }

                if (!shouldLog) continue;

                var log = new AuditLog
                {
                    EntityTable = entityName,
                    EntityId = entityId,
                    Action = action,
                    FieldName = property.Metadata.Name,
                    OldValue = oldValue,
                    NewValue = newValue,
                    ChangeSetId = changeSetId,
                    CreatorId = currentUserId,
                    CreatedAt = now
                };
                context.Set<AuditLog>().Add(log);
                if (entry.State == EntityState.Added)
                {
                    _pendingAddedLogs.Add((log, entry));
                }
            }
        }
    }
    private static string? FormatValue(object? value) => value switch
    {
        null => null,
        decimal d => d.ToString(System.Globalization.CultureInfo.InvariantCulture),
        float f => f.ToString(System.Globalization.CultureInfo.InvariantCulture),
        double dbl => dbl.ToString(System.Globalization.CultureInfo.InvariantCulture),
        _ => value.ToString()
    };
    private static List<ulong> GetHardDeletedUserIds(DbContext? context)
    {
        if (context == null) return [];

        return context.ChangeTracker.Entries<ApplicationUser>()
            .Where(e => e.State == EntityState.Deleted)
            .Select(e => e.Entity.Id)
            .ToList();
    }

    private static void HandleHardDeleteCycles(DbContext? context)
    {
        var userIds = GetHardDeletedUserIds(context);
        if (userIds.Count == 0) return;

        ProcessRelatedEntities(context!, userIds, false).GetAwaiter().GetResult();
    }

    private static async Task HandleHardDeleteCyclesAsync(DbContext? context, CancellationToken cancellationToken)
    {
        var userIds = GetHardDeletedUserIds(context);
        if (userIds.Count == 0) return;

        await ProcessRelatedEntities(context!, userIds, true, cancellationToken);
    }

    private static async Task ProcessRelatedEntities(
        DbContext context, List<ulong> userIds, bool isAsync,
        CancellationToken cancellationToken = default
    )
    {
        var idsString = string.Join(",", userIds);

        var provider = context.Database.ProviderName ?? string.Empty;
        var qStart = "[";
        var qEnd = "]";
        var useSchema = true;

        if (provider.Contains("PostgreSQL", StringComparison.OrdinalIgnoreCase))
        {
            qStart = "\"";
            qEnd = "\"";
        }
        else if (
            provider.Contains("MySql", StringComparison.OrdinalIgnoreCase) ||
            provider.Contains("MariaDb", StringComparison.OrdinalIgnoreCase)
        )
        {
            qStart = "`";
            qEnd = "`";
        }
        else if (provider.Contains("Sqlite", StringComparison.OrdinalIgnoreCase))
        {
            qStart = "\"";
            qEnd = "\"";
            useSchema = false;
        }

        var foreignKeys = context.Model.GetEntityTypes()
            .SelectMany(e => e.GetForeignKeys())
            .Where(fk => fk.PrincipalEntityType.ClrType == typeof(ApplicationUser));

        foreach (var fk in foreignKeys)
        {
            if (!fk.Properties.All(p => p.IsNullable)) continue;

            var tableName = fk.DeclaringEntityType.GetTableName();
            var schema = fk.DeclaringEntityType.GetSchema();
            var columnName = fk.Properties[0].GetColumnName();

            if (tableName == null) continue;

            string fullTableName;
            if (useSchema && !string.IsNullOrEmpty(schema))
                fullTableName = $"{qStart}{schema}{qEnd}.{qStart}{tableName}{qEnd}";
            else
                fullTableName = $"{qStart}{tableName}{qEnd}";

            var sql =
                $"UPDATE {fullTableName} SET {qStart}{columnName}{qEnd} = NULL WHERE {qStart}{columnName}{qEnd} IN ({idsString})";

            if (isAsync)
                await context.Database.ExecuteSqlRawAsync(sql, cancellationToken);
            else
                context.Database.ExecuteSqlRaw(sql);
        }
    }


}

public static class Extensions
{
    public static bool HasChangedOwnedEntities(this EntityEntry entry)
    {
        return entry.References.Any(r =>
            r.TargetEntry != null &&
            r.TargetEntry.Metadata.IsOwned() &&
            r.TargetEntry.State is EntityState.Added or EntityState.Modified
        );
    }
}
