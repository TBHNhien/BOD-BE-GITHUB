using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class CrmLeadRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<CrmLead>(dbContextResolver), ICrmLeadRepository
{
    public async Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code, cancellationToken);
    }

    public Task<List<ulong>> GetIndustryIdsAsync(ulong leadId, CancellationToken cancellationToken = default) =>
        GetDbContext().CrmLeadIndustries.AsNoTracking()
            .Where(x => x.CrmLeadId == leadId && x.Industry.DeletedAt == null)
            .OrderBy(x => x.IndustryId)
            .Select(x => x.IndustryId)
            .ToListAsync(cancellationToken);

    public async Task SyncIndustriesAsync(ulong leadId, IReadOnlyCollection<ulong> industryIds, CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();
        var wanted = industryIds.Distinct().ToHashSet();
        var existing = await db.CrmLeadIndustries
            .Where(x => x.CrmLeadId == leadId)
            .ToListAsync(cancellationToken);

        var toRemove = existing.Where(x => !wanted.Contains(x.IndustryId)).ToList();
        if (toRemove.Count > 0)
            db.CrmLeadIndustries.RemoveRange(toRemove);

        var existingIds = existing.Select(x => x.IndustryId).ToHashSet();
        foreach (var industryId in wanted.Except(existingIds))
        {
            db.CrmLeadIndustries.Add(new CrmLeadIndustry
            {
                CrmLeadId = leadId,
                IndustryId = industryId
            });
        }
    }

    public async Task<Dictionary<ulong, List<(ulong Id, string Code, string Name)>>> GetIndustriesByLeadIdsAsync(
        IReadOnlyCollection<ulong> leadIds, CancellationToken cancellationToken = default)
    {
        if (leadIds.Count == 0)
            return [];

        var rows = await GetDbContext().CrmLeadIndustries.AsNoTracking()
            .Where(x => leadIds.Contains(x.CrmLeadId) && x.Industry.DeletedAt == null)
            .OrderBy(x => x.Industry.Name).ThenBy(x => x.IndustryId)
            .Select(x => new { x.CrmLeadId, x.IndustryId, x.Industry.Code, x.Industry.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.CrmLeadId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => (x.IndustryId, x.Code, x.Name)).ToList());
    }
}
