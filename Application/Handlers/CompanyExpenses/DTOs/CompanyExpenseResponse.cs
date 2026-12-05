using System.Text.Json.Serialization;
using Domain.Enums;
using Domain.Entities.Business;
using Mapster;

namespace Application.Handlers.CompanyExpenses.DTOs;

public class CompanyExpenseResponse
{
    internal const string ReportingCurrency = "VND";

    public ulong Id { get; set; }
    public ExpensePeriodType PeriodType { get; set; }
    public DateOnly PeriodStart { get; set; }
    public ulong CategoryId { get; set; }
    public string CategoryCode { get; set; } = string.Empty;
    public string CategoryName { get; set; } = string.Empty;
    public bool CategoryIsActive { get; set; }
    public bool CategoryIsDeleted { get; set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? Amount { get; set; }
    public string Currency => ReportingCurrency;
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<CompanyExpense, CompanyExpenseResponse>()
                .Map(x => x.CategoryCode, x => x.Category.Code)
                .Map(x => x.CategoryName, x => x.Category.Name)
                .Map(x => x.CategoryIsActive, x => x.Category.IsActive)
                .Map(x => x.CategoryIsDeleted, x => x.Category.DeletedAt != null);
    }
}
