using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>
/// Minimal financial contract record for a MebiOS/SaaS deal or renewal.
/// Preserves agreed contract value per signing/renewal without overwriting historical deals on the subscription.
/// </summary>
public class SaasContract : DeletionAuditedEntity
{
    public ulong? OpportunityId { get; set; }
    public CrmOpportunity? Opportunity { get; set; }

    public ulong SubscriptionId { get; set; }
    public SaasSubscription Subscription { get; set; } = null!;

    public ulong ProductId { get; set; }
    public Product Product { get; set; } = null!;

    public ulong PartnerId { get; set; }
    public Partner Partner { get; set; } = null!;

    /// <summary>Total committed contract value (NET excluding tax, manually confirmed).</summary>
    public decimal ContractValue { get; set; }
    /// <summary>Signing/closing date used for period attribution.</summary>
    public required DateOnly SignedAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public string Currency { get; set; } = "VND";
    public SaasContractStatus Status { get; set; } = SaasContractStatus.CONFIRMED;
    public string? Notes { get; set; }

    public IList<SaasPaymentSchedule> PaymentSchedules { get; set; } = [];
}
