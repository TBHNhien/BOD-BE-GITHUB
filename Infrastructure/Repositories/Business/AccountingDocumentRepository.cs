using Application.Common.Helpers;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class AccountingDocumentRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AccountingDocument>(dbContextResolver), IAccountingDocumentRepository
{
    public async Task<AccountingDocument?> GetWithDetailsAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();
        return await dbContext.AccountingDocuments
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.FileAttachment)
            .FirstOrDefaultAsync(x => x.Id == id && x.DeletedAt == null, cancellationToken);
    }

    public async Task<AccountingDocument?> GetForUpdateWithFileAsync(ulong id, CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        return await dbContext.AccountingDocuments
            .Include(x => x.FileAttachment)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
    }

    public async Task<List<AccountingDocument>> GetListWithDetailsAsync(
        int? year,
        ulong? categoryId,
        AccountingDocumentStatus? status,
        string? search,
        CancellationToken cancellationToken = default)
    {
        var dbContext = GetDbContext();
        using var scope = dbContext.DisableSoftDelete();

        IQueryable<AccountingDocument> query = dbContext.AccountingDocuments
            .AsNoTracking()
            .Include(x => x.Category)
            .Include(x => x.FileAttachment)
            .Where(x => x.DeletedAt == null);

        if (year.HasValue)
            query = query.Where(x => x.Year == year.Value);

        if (categoryId.HasValue)
            query = query.Where(x => x.CategoryId == categoryId.Value);

        if (status.HasValue)
            query = query.Where(x => x.Status == status.Value);

        var searchPredicate = SearchNormalizer.BuildVietnameseTextSearchPredicate<AccountingDocument>(
            search?.Trim(),
            x => x.Title,
            x => x.PeriodLabel,
            x => x.FileAttachment.FileName);

        if (searchPredicate != null)
            query = query.Where(searchPredicate);

        return await query
            .OrderBy(x => x.Category.SortOrder)
            .ThenBy(x => x.Category.Name)
            .ThenByDescending(x => x.DocumentDate)
            .ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
    }
}
