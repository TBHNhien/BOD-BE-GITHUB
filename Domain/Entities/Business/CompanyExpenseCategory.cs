using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class CompanyExpenseCategory : DeletionAuditedEntity
{
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    public IList<CompanyExpense> Expenses { get; set; } = [];
}
