using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class SaasCategory : DeletionAuditedEntity
{
    public ulong ProductId { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    /// <summary>Listed package price in VND for the configured billing cycle.</summary>
    public decimal? Price { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    public Product Product { get; set; } = null!;
    public IList<SaasSubscription> Subscriptions { get; set; } = [];
}
