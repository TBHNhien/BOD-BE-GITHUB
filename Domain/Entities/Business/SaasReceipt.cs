using Domain.Entities.Base;

namespace Domain.Entities.Business;

/// <summary>Manually entered cash collection transaction allocated to one SaasPaymentSchedule.</summary>
public class SaasReceipt : DeletionAuditedEntity
{
    public ulong PaymentScheduleId { get; set; }
    public SaasPaymentSchedule PaymentSchedule { get; set; } = null!;

    public required DateOnly ReceivedDate { get; set; }
    /// <summary>Collected amount allocated to the schedule (NET excluding tax, > 0).</summary>
    public decimal Amount { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }

    public bool IsVoided { get; set; }
    public DateTime? VoidedAt { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public string? VoidReason { get; set; }
}
