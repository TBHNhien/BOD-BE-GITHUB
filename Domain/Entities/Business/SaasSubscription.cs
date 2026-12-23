using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>A customer's recurring plan on a SaaS product. Source of MRR, ARR, renewals and churn.</summary>
public class SaasSubscription : DeletionAuditedEntity
{
    public ulong? ProjectId { get; set; }
    public Project? Project { get; set; }
    public ulong? PartnerId { get; set; }
    public Partner? Partner { get; set; }
    public ulong? ProductId { get; set; }
    public Product? Product { get; set; }
    /// <summary>Product name as entered. Kept even when the product link is removed.</summary>
    public string ProductName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public ulong? SaasCategoryId { get; set; }
    public SaasCategory? SaasCategory { get; set; }
    public SaasPlanTier? PlanTier { get; set; }
    public SaasBillingCycle? BillingCycle { get; set; }
    /// <summary>Snapshot of the selected category's listed price in VND at the time of entry/change.</summary>
    public decimal? ListPrice { get; set; }
    /// <summary>Monthly recurring revenue in VND.</summary>
    public decimal? Mrr { get; set; }
    /// <summary>Sales commission in VND of the won deal, paid once at <see cref="StartDate"/>. Null means not entered.</summary>
    public decimal? CommissionAmount { get; set; }
    /// <summary>Number of user accounts/seats included in this subscription (nullable when unspecified).</summary>
    public int? AccountCount { get; set; }
    public required DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasSubscriptionStatus Status { get; set; } = SaasSubscriptionStatus.ACTIVE;
    public DateOnly? RenewedAt { get; set; }
    public string? Notes { get; set; }

    public IList<SaasContract> Contracts { get; set; } = [];
}
