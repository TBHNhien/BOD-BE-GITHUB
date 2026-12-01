using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class CompanyExpenseRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CompanyExpense>(dbContextResolver), ICompanyExpenseRepository
{
    public Task<CompanyExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().CompanyExpenses
            .FromSql($"SELECT * FROM company_expenses WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
