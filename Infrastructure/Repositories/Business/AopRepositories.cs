using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AopPlanRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AopPlan>(dbContextResolver), IAopPlanRepository
{
    public Task<AopPlan?> GetFullByCompanyAndYearAsync(
        string companyCode, int year, CancellationToken cancellationToken) =>
        GetDbContext().AopPlans
            .AsNoTracking()
            .AsSplitQuery()
            .Include(x => x.Months)
                .ThenInclude(m => m.Revenues)
            .Include(x => x.Months)
                .ThenInclude(m => m.Expenses)
            .Include(x => x.Documents)
                .ThenInclude(d => d.FileAttachment)
            .FirstOrDefaultAsync(
                x => x.CompanyCode == companyCode && x.Year == year,
                cancellationToken);

    public async Task<AopPlan?> GetForUpdateByCompanyAndYearAsync(
        string companyCode, int year, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var plan = await db.AopPlans
            .FromSql($"SELECT * FROM aop_plans WHERE company_code = {companyCode} AND year = {year} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (plan == null)
            return null;

        await db.Entry(plan).Collection(x => x.Months).LoadAsync(cancellationToken);
        foreach (var month in plan.Months)
        {
            await db.Entry(month).Collection(x => x.Revenues).LoadAsync(cancellationToken);
            await db.Entry(month).Collection(x => x.Expenses).LoadAsync(cancellationToken);
        }

        await db.Entry(plan).Collection(x => x.Documents).Query()
            .Include(d => d.FileAttachment)
            .LoadAsync(cancellationToken);

        return plan;
    }

    public async Task<List<CompanyExpenseCategory>> GetExpenseCategoriesAsync(
        bool includeInactiveAndDeleted, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        if (includeInactiveAndDeleted)
        {
            using var scope = db.DisableSoftDelete();
            return await db.CompanyExpenseCategories
                .AsNoTracking()
                .OrderBy(x => x.SortOrder)
                .ThenBy(x => x.Name)
                .ThenBy(x => x.Id)
                .ToListAsync(cancellationToken);
        }

        return await db.CompanyExpenseCategories
            .AsNoTracking()
            .Where(x => x.IsActive)
            .OrderBy(x => x.SortOrder)
            .ThenBy(x => x.Name)
            .ThenBy(x => x.Id)
            .ToListAsync(cancellationToken);
    }

    public Task<List<AopPlanDocument>> GetDocumentsAsync(
        string companyCode, int year, int? month, CancellationToken cancellationToken) =>
        GetDbContext().AopPlanDocuments
            .AsNoTracking()
            .Include(d => d.Plan)
            .Include(d => d.FileAttachment)
            .Where(d => d.Plan.CompanyCode == companyCode
                        && d.Plan.Year == year
                        && (month == null || d.Month == month.Value))
            .OrderBy(d => d.Month)
            .ThenBy(d => d.CreatedAt)
            .ThenBy(d => d.Id)
            .ToListAsync(cancellationToken);

    public Task<AopPlanDocument?> GetDocumentForUpdateAsync(
        string companyCode, int year, ulong documentId, CancellationToken cancellationToken) =>
        GetDbContext().AopPlanDocuments
            .Include(d => d.Plan)
            .Include(d => d.FileAttachment)
            .FirstOrDefaultAsync(
                d => d.Id == documentId && d.Plan.CompanyCode == companyCode && d.Plan.Year == year,
                cancellationToken);

    public Task<AopDocumentUploadBatch?> GetUploadBatchAsync(
        string companyCode, int year, int month, Guid operationId, CancellationToken cancellationToken) =>
        GetDbContext().AopDocumentUploadBatches
            .AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.CompanyCode == companyCode
                     && b.Year == year
                     && b.Month == month
                     && b.OperationId == operationId,
                cancellationToken);

    public void AddUploadBatch(AopDocumentUploadBatch batch) =>
        GetDbContext().AopDocumentUploadBatches.Add(batch);

    public Task<bool> IsStagedFileForYearAsync(
        string companyCode, int year, ulong fileId, CancellationToken cancellationToken)
    {
        var idLong = checked((long)fileId);
        return GetDbContext().AopDocumentUploadBatches
            .AsNoTracking()
            .AnyAsync(
                b => b.CompanyCode == companyCode && b.Year == year && b.FileIds.Contains(idLong),
                cancellationToken);
    }

    public Task<bool> IsFileAttachedAsync(
        ulong fileId, ulong? excludeDocumentId, CancellationToken cancellationToken) =>
        GetDbContext().AopPlanDocuments
            .AsNoTracking()
            .AnyAsync(
                d => d.FileAttachmentId == fileId
                     && (excludeDocumentId == null || d.Id != excludeDocumentId.Value),
                cancellationToken);

    public async Task<FileAttachment?> GetFileAttachmentForYearAsync(
        string companyCode, int year, ulong fileId, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var idLong = checked((long)fileId);

        var belongsToYear = await db.AopPlanDocuments
            .AsNoTracking()
            .AnyAsync(
                d => d.FileAttachmentId == fileId
                     && d.Plan.CompanyCode == companyCode
                     && d.Plan.Year == year,
                cancellationToken)
            || await db.AopDocumentUploadBatches
                .AsNoTracking()
                .AnyAsync(
                    b => b.CompanyCode == companyCode
                         && b.Year == year
                         && b.FileIds.Contains(idLong),
                    cancellationToken);

        if (!belongsToYear)
            return null;

        return await db.FileAttachments
            .AsNoTracking()
            .FirstOrDefaultAsync(
                f => f.Id == fileId && f.AccessScope == FileAccessScope.AOP_PRIVATE,
                cancellationToken);
    }

    public void RemoveDocument(AopPlanDocument document) =>
        GetDbContext().AopPlanDocuments.Remove(document);
}
