using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Commands.UpsertMonthlyMetricSheet;

/// <summary>
/// Replaces everything entered for one section of one month. A code that is omitted or null is cleared.
/// </summary>
public class UpsertMonthlyMetricSheetCommand : IRequest<AppResponse<MonthlyMetricSheetResponse>>
{
    [JsonIgnore]
    public DateOnly PeriodStart { get; set; }

    [JsonIgnore]
    public MonthlyMetricSection Section { get; set; }

    public Dictionary<string, decimal?> Values { get; set; } = new();
    public AccountingClosingStatus? ClosingStatus { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
