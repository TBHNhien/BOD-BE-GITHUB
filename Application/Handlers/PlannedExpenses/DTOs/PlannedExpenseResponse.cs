using Domain.Entities.Business;
using Domain.Enums;
using Mapster;

namespace Application.Handlers.PlannedExpenses.DTOs;

public class PlannedExpenseResponse
{
    public ulong Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public ulong CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public string Currency => "VND";
    public PlannedExpenseApprovalStatus ApprovalStatus { get; set; }
    public ulong? DecidedByUserId { get; set; }
    public DateTime? DecidedAt { get; set; }
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<PlannedExpense, PlannedExpenseResponse>()
                .Map(x => x.CategoryCode, x => x.Category.Code)
                .Map(x => x.CategoryName, x => x.Category.Name);
    }
}
