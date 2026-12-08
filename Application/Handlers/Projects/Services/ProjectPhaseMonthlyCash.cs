using System.Globalization;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

// Read-only legacy compatibility: monthly observations reuse the append-only phase finance table. ReportDate is a month key,
// not an invented transaction date. Two null amounts are an internal removal observation.
public static class ProjectPhaseMonthlyCash
{
    public static DateOnly MonthStart(DateOnly date) => new(date.Year, date.Month, 1);
    public static bool IsMonthly(ProjectPhaseFinance row) => row.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH;
    public static bool HasSource(ProjectPhase phase) => phase.Finances.Any(IsMonthly);
    public static List<ProjectPhaseFinance> Latest(ProjectPhase phase, DateOnly cutoff) => phase.Finances
        .Where(row => IsMonthly(row) && row.ReportDate <= MonthStart(cutoff))
        .GroupBy(row => row.ReportDate)
        .Select(group => group.OrderByDescending(row => row.RecordedAt).ThenByDescending(row => row.ProjectRevision)
            .ThenByDescending(row => row.Id).First())
        .OrderBy(row => row.ReportDate).ToList();
    public static List<ProjectPhaseFinance> Active(ProjectPhase phase, DateOnly cutoff) => Latest(phase, cutoff)
        .Where(row => row.ReceivedAmountCumulative.HasValue || row.PaidCostCumulative.HasValue).ToList();
    public static List<ProjectPhaseCashMonthResponse> Read(ProjectPhase phase, DateOnly cutoff) => Active(phase, cutoff)
        .Select(row => new ProjectPhaseCashMonthResponse(row.ReportDate.ToString("yyyy-MM", CultureInfo.InvariantCulture),
            row.ReceivedAmountCumulative, row.PaidCostCumulative, row.RecordedAt)).ToList();

}
