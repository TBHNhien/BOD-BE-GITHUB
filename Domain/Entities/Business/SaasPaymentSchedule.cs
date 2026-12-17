using Domain.Entities.Base;

namespace Domain.Entities.Business;

/// <summary>Manually entered receivable instalment under a SaasContract.</summary>
public class SaasPaymentSchedule : DeletionAuditedEntity
{
    public ulong ContractId { get; set; }
    public SaasContract Contract { get; set; } = null!;

    public string Title { get; set; } = string.Empty;
    public DateOnly? ServiceFrom { get; set; }
    public DateOnly? ServiceTo { get; set; }
    public required DateOnly DueDate { get; set; }
    /// <summary>Manually entered receivable amount for this instalment (NET excluding tax).</summary>
    public decimal Amount { get; set; }
    public string? Notes { get; set; }

    public IList<SaasReceipt> Receipts { get; set; } = [];
}
