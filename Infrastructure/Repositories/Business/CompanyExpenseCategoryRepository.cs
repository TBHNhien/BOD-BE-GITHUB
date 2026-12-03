using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace Infrastructure.Repositories.Business;

public class CompanyExpenseCategoryRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CompanyExpenseCategory>(dbContextResolver), ICompanyExpenseCategoryRepository
{
    public override void Remove(CompanyExpenseCategory entity)
    {
        var tracker = GetDbContext().ChangeTracker;
        var originalTiming = tracker.CascadeDeleteTiming;
        tracker.CascadeDeleteTiming = CascadeTiming.OnSaveChanges;
        try { base.Remove(entity); }
        finally { tracker.CascadeDeleteTiming = originalTiming; }
    }

    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public Task<CompanyExpenseCategory?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().CompanyExpenseCategories
            .FromSql($"SELECT * FROM company_expense_categories WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public async Task<CompanyExpenseCategory?> GetForUpdateIncludingDeletedAsync(ulong id, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetDbContext().CompanyExpenseCategories
            .FromSql($"SELECT * FROM company_expense_categories WHERE id = {checked((long)id)} FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<CompanyExpenseCategory>> GetForReportingAsync(CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetAllAsync(orderBy: q => q.OrderBy(x => x.SortOrder).ThenBy(x => x.Name).ThenBy(x => x.Id),
            asNoTracking: true, cancellationToken: cancellationToken);
    }
}
