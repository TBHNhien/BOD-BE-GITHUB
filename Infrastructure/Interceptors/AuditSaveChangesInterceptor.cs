using Application.Common.Constants;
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
    IDateTimeService dateTimeService,
    IClientInfoService clientInfoService
) : SaveChangesInterceptor
{
    // Fields that only add noise. Who and when are already stored on each audit row.
    private static readonly HashSet<string> IgnoredProperties = new(StringComparer.Ordinal)
    {
        nameof(ApplicationUser.SecurityStamp),
        nameof(ApplicationUser.ConcurrencyStamp),
        nameof(ApplicationUser.NormalizedUserName),
        nameof(ApplicationUser.NormalizedEmail),
        nameof(ApplicationRole.NormalizedName),
        nameof(ApplicationUser.LastLogin),
        nameof(ICreationAuditedEntity.CreatorId),
        nameof(ICreationAuditedEntity.CreatedAt),
        nameof(IModificationAuditedEntity.LastModifierId),
        nameof(IModificationAuditedEntity.LastModifiedAt)
    };

    // Secrets are recorded as changed, but never with their value.
    private static readonly string[] SensitiveNameParts = ["Password", "Secret", "Hash"];

    // Avoid copying private payloads, credentials and externally synchronized HR data into audit logs.
    private static readonly HashSet<string> ExcludedTables = new(StringComparer.OrdinalIgnoreCase)
    {
        "AspNetUserTokens",
        "ai_chat_conversations",
        "ai_chat_exchanges",
        "ai_chat_exchange_images",
        "hr_departments",
        "hr_employees",
        "hr_sync_logs"
    };

    private readonly List<(AuditLog Log, EntityEntry Entry)> _pendingAddedLogs = new();

    public override InterceptionResult<int> SavingChanges(
        DbContextEventData eventData,
        InterceptionResult<int> result
    )
    {
        EnsureAuditLogsAreAppendOnly(eventData.Context);
        UpdateEntities(eventData.Context);
        LogAllEntityChanges(eventData.Context);
        PrepareAddedAuditLogs(eventData.Context);
        HandleHardDeleteCycles(eventData.Context);

        return base.SavingChanges(eventData, result);
    }

    public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        EnsureAuditLogsAreAppendOnly(eventData.Context);
        UpdateEntities(eventData.Context);
        LogAllEntityChanges(eventData.Context);
        PrepareAddedAuditLogs(eventData.Context);
        await HandleHardDeleteCyclesAsync(eventData.Context, cancellationToken);

        return await base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    public override int SavedChanges(SaveChangesCompletedEventData eventData, int result)
    {
        FillPendingEntityIdsAsync(eventData.Context, false).GetAwaiter().GetResult();
        return base.SavedChanges(eventData, result);
    }

    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default)
    {
        await FillPendingEntityIdsAsync(eventData.Context, true, cancellationToken);
        return await base.SavedChangesAsync(eventData, result, cancellationToken);
    }

    public override void SaveChangesFailed(DbContextErrorEventData eventData)
    {
        _pendingAddedLogs.Clear();
        base.SaveChangesFailed(eventData);
    }

    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default)
    {
        _pendingAddedLogs.Clear();
        return base.SaveChangesFailedAsync(eventData, cancellationToken);
    }

    /// <summary>
    /// Writes the generated keys of newly created entities into their audit rows.
    /// The update runs directly so that it does not depend on a later SaveChanges call.
    /// </summary>
    private async Task FillPendingEntityIdsAsync(
        DbContext? context, bool isAsync, CancellationToken cancellationToken = default)
    {
        if (_pendingAddedLogs.Count == 0) return;

        var pending = _pendingAddedLogs.ToList();
        _pendingAddedLogs.Clear();

        if (context == null) return;

        foreach (var group in pending.GroupBy(p => p.Entry))
        {
            var entityId = BuildEntityId(group.Key);
            if (string.IsNullOrEmpty(entityId)) continue;

            var logIds = group.Select(p => p.Log.Id).Where(id => id != 0).ToList();
            if (logIds.Count == 0) continue;

            var query = context.Set<AuditLog>().Where(l => logIds.Contains(l.Id) && l.EntityId == string.Empty);
            if (isAsync)
                await query.ExecuteUpdateAsync(s => s.SetProperty(l => l.EntityId, entityId), cancellationToken);
            else
                query.ExecuteUpdate(s => s.SetProperty(l => l.EntityId, entityId));

            // Keep the tracked rows in sync without marking them as modified.
            foreach (var (log, _) in group)
            {
                var property = context.Entry(log).Property(l => l.EntityId);
                property.CurrentValue = entityId;
                property.OriginalValue = entityId;
                property.IsModified = false;
            }
        }
    }

    private static string BuildEntityId(EntityEntry entry)
    {
        var primaryKey = entry.Metadata.FindPrimaryKey();
        if (primaryKey == null) return string.Empty;

        return string.Join(",", primaryKey.Properties
            .Select(p => entry.Property(p.Name).CurrentValue?.ToString())
            .Where(v => !string.IsNullOrEmpty(v)));
    }

    private static bool HasTemporaryKey(EntityEntry entry)
    {
        var primaryKey = entry.Metadata.FindPrimaryKey();
        return primaryKey != null && primaryKey.Properties.Any(p => entry.Property(p.Name).IsTemporary);
    }

    private static void EnsureAuditLogsAreAppendOnly(DbContext? context)
    {
        if (context == null) return;

        var changedAuditLog = context.ChangeTracker.Entries<AuditLog>()
            .Any(e => e.State is EntityState.Modified or EntityState.Deleted);

        if (changedAuditLog)
            throw new InvalidOperationException("Audit logs are append-only and cannot be updated or deleted.");
    }

    /// <summary>
    /// Completes audit rows that are added directly, such as authentication events.
    /// </summary>
    private void PrepareAddedAuditLogs(DbContext? context)
    {
        if (context == null) return;

        var addedLogs = context.ChangeTracker.Entries<AuditLog>()
            .Where(e => e.State == EntityState.Added)
            .Select(e => e.Entity)
            .ToList();
        if (addedLogs.Count == 0) return;

        var ipAddress = clientInfoService.IpAddress;
        var userAgent = clientInfoService.UserAgent;
        var now = dateTimeService.UtcNow;

        foreach (var log in addedLogs)
        {
            if (log.ChangeSetId == Guid.Empty)
                log.ChangeSetId = currentOperationService.ChangeSetId ??= Guid.NewGuid();
            log.CreatorId ??= currentUserService.UserId;
            log.CreatedAt ??= now;
            log.IpAddress ??= ipAddress;
            log.UserAgent ??= userAgent;
        }
    }

    private void UpdateEntities(DbContext? context)
    {
        if (context == null) return;

        var currentUserId = currentUserService.UserId;
        var currentDateTime = dateTimeService.UtcNow;

        foreach (var entry in context.ChangeTracker.Entries())
        {
            // Audit rows keep the actor that was set explicitly (for example, the user who logs in).
            if (entry.Entity is AuditLog) continue;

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

    private static bool IsAuditable(EntityEntry entry)
    {
        if (entry.Entity is AuditLog or JwtRefreshToken) return false;

        // OpenIddict applications, authorizations and tokens contain secrets and token payloads.
        if (entry.Metadata.ClrType.Namespace?.StartsWith("OpenIddict", StringComparison.Ordinal) == true)
            return false;

        var tableName = entry.Metadata.GetTableName();
        return tableName == null || !ExcludedTables.Contains(tableName);
    }

    private static bool IsSensitive(EntityEntry entry, string propertyName)
    {
        if (entry.Entity is OtpToken && propertyName == nameof(OtpToken.Code)) return true;

        return SensitiveNameParts.Any(part => propertyName.Contains(part, StringComparison.OrdinalIgnoreCase));
    }

    private static bool IsSoftDelete(EntityEntry entry)
    {
        if (entry.State != EntityState.Modified || entry.Entity is not IDeletionAuditedEntity) return false;

        var deletedAt = entry.Property(nameof(IDeletionAuditedEntity.DeletedAt));
        return deletedAt.IsModified && deletedAt.OriginalValue == null && deletedAt.CurrentValue != null;
    }

    private void LogAllEntityChanges(DbContext? context)
    {
        if (context == null) return;

        var currentUserId = currentUserService.UserId;
        var now = dateTimeService.UtcNow;
        var changeSetId = currentOperationService.ChangeSetId ??= Guid.NewGuid();
        var ipAddress = clientInfoService.IpAddress;
        var userAgent = clientInfoService.UserAgent;

        var entries = context.ChangeTracker
            .Entries()
            .Where(e =>
                IsAuditable(e) &&
                (e.State == EntityState.Added ||
                 e.State == EntityState.Modified ||
                 e.State == EntityState.Deleted))
            .ToList();

        var handledUserRoleEntries = new HashSet<object>();

        foreach (var entry in entries)
        {
            string action = entry.State switch
            {
                EntityState.Added => AuditLogConstants.Actions.Create,
                EntityState.Deleted => AuditLogConstants.Actions.Delete,
                EntityState.Modified when IsSoftDelete(entry) => AuditLogConstants.Actions.Delete,
                EntityState.Modified => AuditLogConstants.Actions.Update,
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
                        Action = oldRoleName == null ? AuditLogConstants.Actions.Create
                                : newRoleName != null ? AuditLogConstants.Actions.Update
                                : AuditLogConstants.Actions.Delete,
                        FieldName = "Role",
                        OldValue = oldRoleName,
                        NewValue = newRoleName,
                        ChangeSetId = changeSetId,
                        CreatorId = currentUserId,
                        CreatedAt = now,
                        IpAddress = ipAddress,
                        UserAgent = userAgent
                    };
                    context.Set<AuditLog>().Add(log);
                }

                continue;
            }

            // -------------------
            // Các entity khác: ghi từng trường thay đổi
            var entityName = entry.Metadata.ClrType.Name;
            // Database-generated keys are only known after saving; they are filled in SavedChanges.
            var waitForGeneratedKey = entry.State == EntityState.Added && HasTemporaryKey(entry);
            var entityId = waitForGeneratedKey ? string.Empty : BuildEntityId(entry);

            foreach (var property in entry.Properties)
            {
                var propertyName = property.Metadata.Name;
                if (property.Metadata.IsPrimaryKey() || IgnoredProperties.Contains(propertyName))
                    continue;

                string? oldValue = null;
                string? newValue = null;
                bool shouldLog = false;

                switch (entry.State)
                {
                    case EntityState.Added:
                        newValue = FormatValue(property.CurrentValue);
                        shouldLog = newValue != null;
                        break;

                    case EntityState.Deleted:
                        oldValue = FormatValue(property.OriginalValue);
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

                if (IsSensitive(entry, propertyName))
                {
                    oldValue = oldValue == null ? null : AuditLogConstants.MaskedValue;
                    newValue = newValue == null ? null : AuditLogConstants.MaskedValue;
                }

                var log = new AuditLog
                {
                    EntityTable = entityName,
                    EntityId = entityId,
                    Action = action,
                    FieldName = propertyName,
                    OldValue = oldValue,
                    NewValue = newValue,
                    ChangeSetId = changeSetId,
                    CreatorId = currentUserId,
                    CreatedAt = now,
                    IpAddress = ipAddress,
                    UserAgent = userAgent
                };
                context.Set<AuditLog>().Add(log);
                if (waitForGeneratedKey)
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
        DateTime dt => dt.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
        DateTimeOffset dto => dto.ToString("O", System.Globalization.CultureInfo.InvariantCulture),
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
            // Audit rows are append-only and keep their original actor.
            if (fk.DeclaringEntityType.ClrType == typeof(AuditLog)) continue;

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
