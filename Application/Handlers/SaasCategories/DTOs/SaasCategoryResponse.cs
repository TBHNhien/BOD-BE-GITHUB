using Domain.Enums;

namespace Application.Handlers.SaasCategories.DTOs;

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
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}
