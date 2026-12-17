using Domain.Entities.Business;
using Domain.Enums;
using Mapster;

namespace Application.Handlers.SaasCategories.DTOs;

public class SaasCategoryResponse
{
    public ulong Id { get; set; }
    public ulong ProductId { get; set; }
    public string ProductCode { get; set; } = string.Empty;
    public string ProductName { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? Price { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public decimal? MonthlyEquivalentPrice => BillingCycle.ToMonthlyAmount(Price);
    public string Currency => "VND";
    public int SortOrder { get; set; }
    public bool IsActive { get; set; }
    public int CustomerCount { get; set; }
    public int AccountCount { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasCategoryResponse FromEntity(SaasCategory category, int customerCount = 0, int accountCount = 0)
    {
        var response = category.Adapt<SaasCategoryResponse>();
        response.ProductCode = category.Product?.Code ?? string.Empty;
        response.ProductName = category.Product?.Name ?? string.Empty;
        response.CustomerCount = customerCount;
        response.AccountCount = accountCount;
        return response;
    }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<SaasCategory, SaasCategoryResponse>()
                .Ignore(x => x.ProductCode)
                .Ignore(x => x.ProductName)
                .Ignore(x => x.CustomerCount)
                .Ignore(x => x.AccountCount);
    }
}
