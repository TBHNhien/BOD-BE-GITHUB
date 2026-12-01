using System.Text.Json.Serialization;
using Domain.Enums;

namespace Application.Handlers.CompanyExpenses.DTOs;

public class CompanyExpenseResponse
{
    internal const string ReportingCurrency = "VND";

    public ulong Id { get; set; }
    public ExpensePeriodType PeriodType { get; set; }
    public DateOnly PeriodStart { get; set; }
    public CompanyExpenseCategory Category { get; set; }
    [JsonNumberHandling(JsonNumberHandling.WriteAsString)]
    public decimal? Amount { get; set; }
    public string Currency => ReportingCurrency;
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}
