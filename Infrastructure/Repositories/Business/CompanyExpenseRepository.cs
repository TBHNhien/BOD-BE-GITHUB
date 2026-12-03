using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Interfaces.Paginate;

namespace Infrastructure.Repositories.Business;

public class CompanyExpenseRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CompanyExpense>(dbContextResolver), ICompanyExpenseRepository
{
    public async Task<CompanyExpenseResponse?> GetForReportingAsync(ulong id, CancellationToken cancellationToken)
    {
        // Include deleted categories in history, but never include deleted expense entries.
        using var scope = GetDbContext().DisableSoftDelete();
        return await FirstOrDefaultAsync<CompanyExpenseResponse>(
            predicate: x => x.Id == id && x.DeletedAt == null,
            asNoTracking: true, cancellationToken: cancellationToken);
    }

    public async Task<IPaginate<CompanyExpenseResponse>> GetPageForReportingAsync(
        Expression<Func<CompanyExpense, bool>> predicate,
        Func<IQueryable<CompanyExpense>, IOrderedQueryable<CompanyExpense>> orderBy,
        int page, int size, CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await GetPagingListAsync<CompanyExpenseResponse>(
            predicate: predicate.AndAlso(x => x.DeletedAt == null), orderBy: orderBy,
            page: page, size: size, cancellationToken: cancellationToken);
    }

    public Task<CompanyExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().CompanyExpenses
            .FromSql($"SELECT * FROM company_expenses WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
