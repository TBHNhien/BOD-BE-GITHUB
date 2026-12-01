using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

public class CompanyExpense : DeletionAuditedEntity
{
    public required ExpensePeriodType PeriodType { get; set; }
    public required DateOnly PeriodStart { get; set; }
    public required CompanyExpenseCategory Category { get; set; }
    public decimal? Amount { get; set; }
    public string? Notes { get; set; }
}
