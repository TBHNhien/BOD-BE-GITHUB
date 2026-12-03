using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.MonthlyMetrics.DTOs;

public class MonthlyMetricSheetResponse
{
    /// <summary>0 when nothing has been entered for the section yet.</summary>
    public ulong Id { get; set; }
    public DateOnly PeriodStart { get; set; }
    public MonthlyMetricSection Section { get; set; }
    public AccountingClosingStatus? ClosingStatus { get; set; }
    public string? Notes { get; set; }
    /// <summary>Entered figures by metric code. A code that is absent has not been entered.</summary>
    public Dictionary<string, decimal> Values { get; set; } = new();
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static MonthlyMetricSheetResponse From(MonthlyMetricSheet sheet) => new()
    {
        Id = sheet.Id,
        PeriodStart = sheet.PeriodStart,
        Section = sheet.Section,
        ClosingStatus = sheet.ClosingStatus,
        Notes = sheet.Notes,
        Values = sheet.Values.ToDictionary(x => x.MetricCode, x => x.Value, StringComparer.Ordinal),
        CreatorId = sheet.CreatorId,
        CreatedAt = sheet.CreatedAt,
        LastModifierId = sheet.LastModifierId,
        LastModifiedAt = sheet.LastModifiedAt
    };

    public static MonthlyMetricSheetResponse Empty(DateOnly periodStart, MonthlyMetricSection section) => new()
    {
        PeriodStart = periodStart,
        Section = section
    };
}
