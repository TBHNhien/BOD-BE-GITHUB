using Application.Handlers.Industries.DTOs;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProductRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Product>(dbContextResolver), IProductRepository
{
    public Task<List<ProductPartnerResponse>> GetProductPartnersAsync(
        ulong productId, CancellationToken cancellationToken) =>
        GetDbContext().ProductPartners.AsNoTracking()
            .Where(link => link.ProductId == productId)
            .OrderBy(link => link.PartnerId).ThenBy(link => link.RelationType)
            .Select(link => new ProductPartnerResponse(
                link.PartnerId, link.Partner.Code, link.Partner.Name, link.RelationType, link.Notes))
            .ToListAsync(cancellationToken);

    // Called inside the caller's transaction, after locking an existing Product for update.
    // A new Product is attached only after every target has been validated.
    public async Task<bool> SyncPartnerLinksAsync(
        Product product, ProductPartnerLinkRequest[] items, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var partnerIds = items.Select(item => checked((long)item.PartnerId)).Distinct().ToArray();
        if (partnerIds.Length > 0)
        {
            var existingIds = await db.Partners
                .FromSql($"SELECT * FROM partners WHERE id = ANY ({partnerIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .Select(partner => partner.Id)
                .ToListAsync(cancellationToken);
            if (existingIds.Count != partnerIds.Length)
                return false;
        }

        var existingLinks = product.Id == 0
            ? new Dictionary<(ulong, string), ProductPartner>()
            : await db.ProductPartners.Where(link => link.ProductId == product.Id)
                .ToDictionaryAsync(link => (link.PartnerId, link.RelationType), cancellationToken);

        foreach (var item in items)
        {
            if (existingLinks.Remove((item.PartnerId, item.RelationType), out var link))
                link.Notes = item.Notes;
            else
                product.ProductPartners.Add(new ProductPartner
                {
                    PartnerId = item.PartnerId,
                    RelationType = item.RelationType,
                    Notes = item.Notes
                });
        }

        db.ProductPartners.RemoveRange(existingLinks.Values);
        return true;
    }

    public async Task<Product?> GetForUpdateAsync(
        ulong id, bool includeIndustries, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        // Serialize updates before loading the current associations.
        var product = await db.Products
            .FromSql($"SELECT * FROM products WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);
        if (product != null && includeIndustries)
            await db.Entry(product).Collection(p => p.ProductIndustries).LoadAsync(cancellationToken);
        return product;
    }

    public Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken) =>
        GetDbContext().Industries.CountAsync(i => ids.Contains(i.Id), cancellationToken);

    public Task<List<IndustryLookupResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken) =>
        GetDbContext().Industries.AsNoTracking()
            .OrderBy(i => i.Name).ThenBy(i => i.Id)
            .Select(i => new IndustryLookupResponse(i.Id, i.Code, i.Name, i.IsActive))
            .ToListAsync(cancellationToken);

    public void RemoveIndustryLinks(IEnumerable<ProductIndustry> links) =>
        GetDbContext().ProductIndustries.RemoveRange(links);

    public void MarkUpdated(Product product) =>
        GetDbContext().Entry(product).Property(p => p.LastModifiedAt).IsModified = true;

    public async Task<bool> CodeExistsAsync(
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        // The unique index also reserves codes belonging to soft-deleted products.
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value),
            cancellationToken);
    }
}
