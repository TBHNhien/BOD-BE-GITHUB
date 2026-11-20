using Application.Handlers.Industries.DTOs;
using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProductRepository : IBaseRepository<Product>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Product?> GetForUpdateAsync(ulong id, bool includeIndustries, CancellationToken cancellationToken);
    Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken);
    Task<List<IndustryLookupResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken);
    void RemoveIndustryLinks(IEnumerable<ProductIndustry> links);
    void MarkUpdated(Product product);
    Task<List<ProductPartnerResponse>> GetProductPartnersAsync(ulong productId, CancellationToken cancellationToken);
    Task<bool> SyncPartnerLinksAsync(Product product, ProductPartnerLinkRequest[] items, CancellationToken cancellationToken);
}
