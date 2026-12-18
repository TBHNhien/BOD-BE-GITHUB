using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>One instalment a customer owes under a contract. Feeds collected, upcoming and overdue receivables.</summary>
// Không còn endpoint/handler dùng (BOD 17/12); giữ bảng để bảo toàn dữ liệu, xóa bảng bằng migration riêng khi sếp xác nhận.
public class PaymentMilestone : DeletionAuditedEntity
{
    /// <summary>Linked project, when the contract belongs to one already in the system.</summary>
    public ulong? ProjectId { get; set; }
    public Project? Project { get; set; }
    /// <summary>Project or contract name as entered. Kept even when the project link is removed.</summary>
    public string ProjectName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public required DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public PaymentMilestoneStatus Status { get; set; } = PaymentMilestoneStatus.PLANNED;
    public DateOnly? PaidDate { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? Notes { get; set; }
}
