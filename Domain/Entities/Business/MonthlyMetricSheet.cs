using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>
/// Manually entered figures of one section for one month. A missing value means "not entered",
/// which is different from an entered zero.
/// </summary>
public class MonthlyMetricSheet : ModificationAuditedEntity
{
    /// <summary>First day of the month.</summary>
    public required DateOnly PeriodStart { get; set; }
    public required MonthlyMetricSection Section { get; set; }
    public AccountingClosingStatus? ClosingStatus { get; set; }
    public string? Notes { get; set; }
    public IList<MonthlyMetricValue> Values { get; set; } = [];
}

public class MonthlyMetricValue
{
    public ulong SheetId { get; set; }
    public string MetricCode { get; set; } = string.Empty;
    public decimal Value { get; set; }
    public MonthlyMetricSheet Sheet { get; set; } = null!;
}
