using Application.Common.Configs;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services;

public class HrSyncService(
    IHrSystemClient hrSystemClient,
    MebiCoreDbContext dbContext,
    IUnitOfWork unitOfWork,
    IDateTimeService dateTimeService,
    IOptions<HrSyncConfig> options,
    ILogger<HrSyncService> logger
) : IHrSyncService
{
    private static readonly SemaphoreSlim SyncLock = new(1, 1);
    private static readonly TimeSpan CursorSafetyBuffer = TimeSpan.FromMinutes(1);

    public async Task<HrSyncResultDto> SyncAsync(
        bool forceFullSync,
        string triggerSource,
        ulong? triggeredByUserId,
        CancellationToken cancellationToken = default)
    {
        var config = options.Value;
        var sourceName = string.IsNullOrWhiteSpace(config.SourceName) ? "MebiRecruitment" : config.SourceName.Trim();
        var startedAt = dateTimeService.UtcNow;

        if (!await SyncLock.WaitAsync(0, cancellationToken))
        {
            return new HrSyncResultDto
            {
                ExternalSource = sourceName,
                SyncType = forceFullSync ? nameof(HrSyncType.FULL) : nameof(HrSyncType.INCREMENTAL),
                TriggerSource = triggerSource,
                Status = nameof(HrSyncStatus.RUNNING),
                StartedAt = startedAt,
                ErrorMessage = "Another HR sync operation is currently in progress."
            };
        }

        HrSyncLog? syncLog = null;
        try
        {
            DateTime? previousCursorUtc = null;
            DateTime? cursorUsedUtc = null;

            if (!forceFullSync)
            {
                previousCursorUtc = await dbContext.HrSyncLogs
                    .AsNoTracking()
                    .Where(x => x.ExternalSource == sourceName
                                && x.Status == HrSyncStatus.SUCCESS
                                && x.NextCursorUtc != null)
                    .OrderByDescending(x => x.CompletedAt)
                    .ThenByDescending(x => x.Id)
                    .Select(x => x.NextCursorUtc)
                    .FirstOrDefaultAsync(cancellationToken);

                if (previousCursorUtc.HasValue)
                    cursorUsedUtc = previousCursorUtc.Value.Subtract(CursorSafetyBuffer);
            }

            var syncType = cursorUsedUtc.HasValue ? HrSyncType.INCREMENTAL : HrSyncType.FULL;

            syncLog = new HrSyncLog
            {
                ExternalSource = sourceName,
                SyncType = syncType,
                TriggerSource = triggerSource,
                TriggeredByUserId = triggeredByUserId,
                Status = HrSyncStatus.RUNNING,
                CursorUsedUtc = cursorUsedUtc,
                StartedAt = startedAt
            };

            dbContext.HrSyncLogs.Add(syncLog);
            await dbContext.SaveChangesAsync(cancellationToken);

            // Step 1: Always full-sync departments so removed departments are deactivated locally.
            var (departmentsUpserted, departmentsDeactivated) =
                await SyncDepartmentsAsync(sourceName, cancellationToken);

            // Step 2: Sync employees (incremental if cursor exists, otherwise full).
            var pageSize = Math.Clamp(config.PageSize, 1, 500);
            var (employeesUpserted, maxSourceUpdatedAt) =
                await SyncEmployeesAsync(sourceName, pageSize, cursorUsedUtc, cancellationToken);

            var nextCursorUtc = maxSourceUpdatedAt ?? previousCursorUtc ?? startedAt;
            var completedAt = dateTimeService.UtcNow;

            syncLog.Status = HrSyncStatus.SUCCESS;
            syncLog.DepartmentsUpserted = departmentsUpserted;
            syncLog.DepartmentsDeactivated = departmentsDeactivated;
            syncLog.EmployeesUpserted = employeesUpserted;
            syncLog.NextCursorUtc = nextCursorUtc;
            syncLog.CompletedAt = completedAt;

            await dbContext.SaveChangesAsync(cancellationToken);

            logger.LogInformation(
                "HR sync ({SyncType}/{TriggerSource}) succeeded. Departments: +{DeptUpserted}/-{DeptDeactivated}, Employees: +{EmpUpserted}, NextCursor: {NextCursor}",
                syncType, triggerSource, departmentsUpserted, departmentsDeactivated, employeesUpserted, nextCursorUtc);

            return MapResult(syncLog);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "HR sync ({TriggerSource}) failed for source {Source}", triggerSource, sourceName);

            var errorMessage = ex.Message.Length > 3900 ? ex.Message[..3900] : ex.Message;
            if (syncLog != null)
            {
                syncLog.Status = HrSyncStatus.FAILED;
                syncLog.CompletedAt = dateTimeService.UtcNow;
                syncLog.ErrorMessage = errorMessage;

                try
                {
                    await dbContext.SaveChangesAsync(CancellationToken.None);
                }
                catch (Exception saveEx)
                {
                    logger.LogError(saveEx, "Failed to persist FAILED status on HrSyncLog {LogId}", syncLog.Id);
                }

                return MapResult(syncLog);
            }

            return new HrSyncResultDto
            {
                ExternalSource = sourceName,
                SyncType = forceFullSync ? nameof(HrSyncType.FULL) : nameof(HrSyncType.INCREMENTAL),
                TriggerSource = triggerSource,
                Status = nameof(HrSyncStatus.FAILED),
                StartedAt = startedAt,
                CompletedAt = dateTimeService.UtcNow,
                ErrorMessage = errorMessage
            };
        }
        finally
        {
            SyncLock.Release();
        }
    }

    private async Task<(int Upserted, int Deactivated)> SyncDepartmentsAsync(
        string sourceName,
        CancellationToken cancellationToken)
    {
        var remoteDepartments = await hrSystemClient.GetDepartmentsAsync(cancellationToken);
        var now = dateTimeService.UtcNow;
        var upserted = 0;
        var deactivated = 0;

        await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var existingDepartments = await dbContext.HrDepartments
                .Where(d => d.ExternalSource == sourceName)
                .ToListAsync(ct);

            var existingByExternalId = existingDepartments
                .ToDictionary(d => d.ExternalId, StringComparer.OrdinalIgnoreCase);

            var seenExternalIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (var item in remoteDepartments)
            {
                var externalId = item.Id.Trim();
                if (string.IsNullOrEmpty(externalId))
                    continue;

                seenExternalIds.Add(externalId);
                var code = string.IsNullOrWhiteSpace(item.Code) ? externalId : item.Code.Trim();
                var name = string.IsNullOrWhiteSpace(item.Name) ? code : item.Name.Trim();
                var sourceUpdatedAt = EnsureUtc(item.UpdatedAt);

                if (existingByExternalId.TryGetValue(externalId, out var entity))
                {
                    entity.Code = code;
                    entity.Name = name;
                    entity.ParentExternalId = TrimOrNull(item.ParentId);
                    entity.ManagerExternalEmployeeId = TrimOrNull(item.ManagerEmployeeId);
                    entity.IsActive = item.IsActive;
                    entity.SourceUpdatedAt = sourceUpdatedAt;
                    entity.LastSyncedAt = now;
                }
                else
                {
                    var created = new HrDepartment
                    {
                        ExternalSource = sourceName,
                        ExternalId = externalId,
                        Code = code,
                        Name = name,
                        ParentExternalId = TrimOrNull(item.ParentId),
                        ManagerExternalEmployeeId = TrimOrNull(item.ManagerEmployeeId),
                        IsActive = item.IsActive,
                        SourceUpdatedAt = sourceUpdatedAt,
                        LastSyncedAt = now
                    };
                    dbContext.HrDepartments.Add(created);
                    existingByExternalId[externalId] = created;
                }

                upserted++;
            }

            foreach (var existing in existingDepartments)
            {
                if (!seenExternalIds.Contains(existing.ExternalId) && existing.IsActive)
                {
                    existing.IsActive = false;
                    existing.LastSyncedAt = now;
                    deactivated++;
                }
            }
        }, cancellationToken: cancellationToken);

        return (upserted, deactivated);
    }

    private async Task<(int Upserted, DateTime? MaxSourceUpdatedAt)> SyncEmployeesAsync(
        string sourceName,
        int pageSize,
        DateTime? cursorUsedUtc,
        CancellationToken cancellationToken)
    {
        var departmentsByExternalId = await dbContext.HrDepartments
            .AsNoTracking()
            .Where(d => d.ExternalSource == sourceName)
            .ToDictionaryAsync(
                d => d.ExternalId,
                d => new { d.Id, d.Code, d.Name },
                StringComparer.OrdinalIgnoreCase,
                cancellationToken);

        var totalUpserted = 0;
        DateTime? maxSourceUpdatedAt = null;
        var page = 1;

        while (true)
        {
            var pageData = await hrSystemClient.GetEmployeesPageAsync(page, pageSize, cursorUsedUtc, cancellationToken);
            if (pageData.Items.Count == 0)
                break;

            var now = dateTimeService.UtcNow;

            await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var externalIds = pageData.Items
                    .Select(x => x.Id.Trim())
                    .Where(id => !string.IsNullOrEmpty(id))
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .ToList();

                var existingEmployees = await dbContext.HrEmployees
                    .Where(e => e.ExternalSource == sourceName && externalIds.Contains(e.ExternalId))
                    .ToListAsync(ct);

                var existingByExternalId = existingEmployees
                    .ToDictionary(e => e.ExternalId, StringComparer.OrdinalIgnoreCase);

                foreach (var item in pageData.Items)
                {
                    var externalId = item.Id.Trim();
                    if (string.IsNullOrEmpty(externalId))
                        continue;

                    var employeeCode = string.IsNullOrWhiteSpace(item.EmployeeCode) ? externalId : item.EmployeeCode.Trim();
                    var fullName = string.IsNullOrWhiteSpace(item.FullName) ? employeeCode : item.FullName.Trim();
                    var departmentExternalId = TrimOrNull(item.DepartmentId);
                    ulong? departmentId = null;
                    var departmentCode = TrimOrNull(item.DepartmentCode);
                    var departmentName = TrimOrNull(item.DepartmentName);

                    if (departmentExternalId != null &&
                        departmentsByExternalId.TryGetValue(departmentExternalId, out var dept))
                    {
                        departmentId = dept.Id;
                        departmentCode ??= dept.Code;
                        departmentName ??= dept.Name;
                    }

                    var status = ParseEmployeeStatus(item.Status, externalId);
                    var sourceUpdatedAt = EnsureUtc(item.UpdatedAt);

                    if (!maxSourceUpdatedAt.HasValue || sourceUpdatedAt > maxSourceUpdatedAt.Value)
                        maxSourceUpdatedAt = sourceUpdatedAt;

                    if (existingByExternalId.TryGetValue(externalId, out var entity))
                    {
                        entity.EmployeeCode = employeeCode;
                        entity.FullName = fullName;
                        entity.Email = TrimOrNull(item.Email);
                        entity.Phone = TrimOrNull(item.Phone);
                        entity.DepartmentId = departmentId;
                        entity.DepartmentExternalId = departmentExternalId;
                        entity.DepartmentCode = departmentCode;
                        entity.DepartmentName = departmentName;
                        entity.ManagerExternalEmployeeId = TrimOrNull(item.ManagerEmployeeId);
                        entity.JobTitle = TrimOrNull(item.JobTitle);
                        entity.Status = status;
                        entity.JoinDate = item.JoinDate;
                        entity.ResignDate = item.ResignDate;
                        entity.IsDeletedAtSource = item.IsDeleted;
                        entity.SourceUpdatedAt = sourceUpdatedAt;
                        entity.LastSyncedAt = now;
                    }
                    else
                    {
                        var created = new HrEmployee
                        {
                            ExternalSource = sourceName,
                            ExternalId = externalId,
                            EmployeeCode = employeeCode,
                            FullName = fullName,
                            Email = TrimOrNull(item.Email),
                            Phone = TrimOrNull(item.Phone),
                            DepartmentId = departmentId,
                            DepartmentExternalId = departmentExternalId,
                            DepartmentCode = departmentCode,
                            DepartmentName = departmentName,
                            ManagerExternalEmployeeId = TrimOrNull(item.ManagerEmployeeId),
                            JobTitle = TrimOrNull(item.JobTitle),
                            Status = status,
                            JoinDate = item.JoinDate,
                            ResignDate = item.ResignDate,
                            IsDeletedAtSource = item.IsDeleted,
                            SourceUpdatedAt = sourceUpdatedAt,
                            LastSyncedAt = now
                        };
                        dbContext.HrEmployees.Add(created);
                        existingByExternalId[externalId] = created;
                    }

                    totalUpserted++;
                }
            }, cancellationToken: cancellationToken);

            if (pageData.TotalPages <= 0 || page >= pageData.TotalPages)
                break;

            page++;
        }

        return (totalUpserted, maxSourceUpdatedAt);
    }

    private HrEmployeeStatus ParseEmployeeStatus(string? rawStatus, string externalId)
    {
        if (!string.IsNullOrWhiteSpace(rawStatus) &&
            Enum.TryParse<HrEmployeeStatus>(rawStatus.Trim(), ignoreCase: true, out var parsed))
        {
            return parsed;
        }

        logger.LogWarning(
            "Unknown HR employee status '{Status}' for externalId {ExternalId}; defaulting to ACTIVE.",
            rawStatus, externalId);
        return HrEmployeeStatus.ACTIVE;
    }

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };

    private static string? TrimOrNull(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static HrSyncResultDto MapResult(HrSyncLog log) => new()
    {
        SyncLogId = log.Id,
        ExternalSource = log.ExternalSource,
        SyncType = log.SyncType.ToString(),
        TriggerSource = log.TriggerSource,
        Status = log.Status.ToString(),
        CursorUsedUtc = log.CursorUsedUtc,
        NextCursorUtc = log.NextCursorUtc,
        DepartmentsUpserted = log.DepartmentsUpserted,
        DepartmentsDeactivated = log.DepartmentsDeactivated,
        EmployeesUpserted = log.EmployeesUpserted,
        StartedAt = log.StartedAt,
        CompletedAt = log.CompletedAt,
        ErrorMessage = log.ErrorMessage
    };
}
