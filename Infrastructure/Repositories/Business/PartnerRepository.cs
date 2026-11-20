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
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            partner => partner.Code == code && (!excludingId.HasValue || partner.Id != excludingId.Value),
            cancellationToken);
    }

    public Task<Partner?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken) =>
        GetDbContext().Partners
            // Serialize updates and deletes, including against the lock used by Project–Partner sync.
            .FromSql($"SELECT * FROM partners WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
}
