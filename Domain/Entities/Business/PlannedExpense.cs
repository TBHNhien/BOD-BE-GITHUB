using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>
/// An expense the company expects to pay. Planned expenses are approved on entry: there is no approval step.
/// <see cref="ApprovalStatus"/>, <see cref="DecidedByUserId"/> and <see cref="DecidedAt"/> are kept for older records.
/// Không còn endpoint/handler dùng (BOD 17/12); giữ bảng để bảo toàn dữ liệu, xóa bảng bằng migration riêng khi sếp xác nhận.
/// </summary>
public class PlannedExpense : DeletionAuditedEntity
{
    public string Title { get; set; } = string.Empty;
    public required ulong CategoryId { get; set; }
    public CompanyExpenseCategory Category { get; set; } = null!;
    public required DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public PlannedExpenseApprovalStatus ApprovalStatus { get; set; } = PlannedExpenseApprovalStatus.APPROVED;
    public ulong? DecidedByUserId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? Notes { get; set; }
}
