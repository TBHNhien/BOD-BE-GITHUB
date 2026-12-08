using Domain.Entities.Business;
using Domain.Enums;
using Mapster;

namespace Application.Handlers.SaasCategories.DTOs;

public class SaasCategoryProductResponse
{
    public ulong ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public decimal? RevenueSharePercent { get; set; }
}

public class SaasCategoryResponse
{
    public ulong Id { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? Price { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public decimal? MonthlyEquivalentPrice => BillingCycle.ToMonthlyAmount(Price);
    public string Currency => "VND";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public bool IsCombo => Products.Count > 1;
    public List<SaasCategoryProductResponse> Products { get; set; } = [];
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasCategoryResponse FromEntity(SaasCategory category)
    {
        var response = category.Adapt<SaasCategoryResponse>();
        response.Products = category.CategoryProducts
            .OrderBy(cp => cp.Product?.Name)
            .ThenBy(cp => cp.ProductId)
            .Select(cp => new SaasCategoryProductResponse
            {
                ProductId = cp.ProductId,
                ProductCode = cp.Product?.Code ?? string.Empty,
                ProductName = cp.Product?.Name ?? string.Empty,
                RevenueSharePercent = cp.RevenueSharePercent
            })
            .ToList();
        return response;
    }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<SaasCategory, SaasCategoryResponse>()
                .Ignore(x => x.Products);
    }
}
