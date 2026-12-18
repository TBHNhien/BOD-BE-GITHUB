using Application.Interfaces.Repositories.Business;
using Application.Handlers.Partners.DTOs;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class PartnerRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Partner>(dbContextResolver), IPartnerRepository
{
    public async Task PopulateRelationshipSummariesAsync(
        IList<PartnerListItemResponse> partners, CancellationToken cancellationToken)
    {
        if (partners.Count == 0)
            return;

        var partnerIds = partners.Select(partner => partner.Id).ToArray();
        var db = GetDbContext();
        // Project only summary fields for the current page, and deduplicate roles in SQL.
        var products = await db.ProductPartners.AsNoTracking()
            .Where(link => partnerIds.Contains(link.PartnerId))
            .Select(link => new { link.PartnerId, Id = link.ProductId, link.Product.Code, link.Product.Name })
            .Distinct().OrderBy(item => item.PartnerId).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        var projects = await db.ProjectPartners.AsNoTracking()
            .Where(link => partnerIds.Contains(link.PartnerId))
            .Select(link => new { link.PartnerId, Id = link.ProjectId, link.Project.Code, link.Project.Name })
            .Distinct().OrderBy(item => item.PartnerId).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);

        var productsByPartner = products.ToLookup(item => item.PartnerId);
        var projectsByPartner = projects.ToLookup(item => item.PartnerId);
        foreach (var partner in partners)
        {
            partner.Products = productsByPartner[partner.Id]
                .Select(item => new PartnerRelationshipSummaryResponse(item.Id, item.Code, item.Name)).ToList();
            partner.Projects = projectsByPartner[partner.Id]
                .Select(item => new PartnerRelationshipSummaryResponse(item.Id, item.Code, item.Name)).ToList();
            partner.ProductCount = partner.Products.Count;
            partner.ProjectCount = partner.Projects.Count;
        }
    }

    public Task<List<PartnerProductResponse>> GetPartnerProductsAsync(
        ulong partnerId, CancellationToken cancellationToken) =>
        GetDbContext().ProductPartners.AsNoTracking()
            .Where(link => link.PartnerId == partnerId)
            .OrderBy(link => link.ProductId).ThenBy(link => link.RelationType)
            .Select(link => new PartnerProductResponse(
                link.ProductId, link.Product.Code, link.Product.Name, link.RelationType, link.Notes))
            .ToListAsync(cancellationToken);

    public async Task<bool> CodeExistsAsync(
        string code, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(partner => partner.Code == code, cancellationToken);
    }

    public Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().Partners
            // Serialize updates and deletes, including against the lock used by Project–Partner sync.
            .FromSql($"SELECT * FROM partners WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

    public Task<List<ulong>> GetIndustryIdsAsync(ulong partnerId, CancellationToken cancellationToken = default) =>
        GetDbContext().PartnerIndustries.AsNoTracking()
            .Where(x => x.PartnerId == partnerId && x.Industry.DeletedAt == null)
            .OrderBy(x => x.IndustryId)
            .Select(x => x.IndustryId)
            .ToListAsync(cancellationToken);

    public async Task SyncIndustriesAsync(ulong partnerId, IReadOnlyCollection<ulong> industryIds, CancellationToken cancellationToken = default)
    {
        var db = GetDbContext();
        var wanted = industryIds.Distinct().ToHashSet();
        var existing = await db.PartnerIndustries
            .Where(x => x.PartnerId == partnerId)
            .ToListAsync(cancellationToken);

        var toRemove = existing.Where(x => !wanted.Contains(x.IndustryId)).ToList();
        if (toRemove.Count > 0)
            db.PartnerIndustries.RemoveRange(toRemove);

        var existingIds = existing.Select(x => x.IndustryId).ToHashSet();
        foreach (var industryId in wanted.Except(existingIds))
        {
            db.PartnerIndustries.Add(new PartnerIndustry
            {
                PartnerId = partnerId,
                IndustryId = industryId
            });
        }
    }

    public async Task<Dictionary<ulong, List<(ulong Id, string Code, string Name)>>> GetIndustriesByPartnerIdsAsync(
        IReadOnlyCollection<ulong> partnerIds, CancellationToken cancellationToken = default)
    {
        if (partnerIds.Count == 0)
            return [];

        var rows = await GetDbContext().PartnerIndustries.AsNoTracking()
            .Where(x => partnerIds.Contains(x.PartnerId) && x.Industry.DeletedAt == null)
            .OrderBy(x => x.Industry.Name).ThenBy(x => x.IndustryId)
            .Select(x => new { x.PartnerId, x.IndustryId, x.Industry.Code, x.Industry.Name })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(x => x.PartnerId)
            .ToDictionary(
                g => g.Key,
                g => g.Select(x => (x.IndustryId, x.Code, x.Name)).ToList());
    }
}
