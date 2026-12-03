using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>An expense the company expects to pay, awaiting or holding an approval decision.</summary>
public class PlannedExpense : DeletionAuditedEntity
{
    public string Title { get; set; } = string.Empty;
    public required ulong CategoryId { get; set; }
    public CompanyExpenseCategory Category { get; set; } = null!;
    public required DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public PlannedExpenseApprovalStatus ApprovalStatus { get; set; } = PlannedExpenseApprovalStatus.PENDING;
    public ulong? DecidedByUserId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? Notes { get; set; }
}
