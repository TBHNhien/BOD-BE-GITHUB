using System.Globalization;
using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using FluentValidation.Results;

namespace Application.Handlers.Projects.Services;

// Monthly observations reuse the append-only phase finance table. ReportDate is a month key,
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

    public static void Validate(ProjectPhase phase, IReadOnlyList<ProjectPhaseCashMonthRequest> rows, DateOnly today)
    {
        var errors = new List<ValidationFailure>();
        if (rows.Count > 0 && phase.ActualStartDate == null)
            errors.Add(new(nameof(phase.ActualStartDate), MessageConstants.ProjectDossier.CashMonthStartRequired));
        var first = phase.ActualStartDate.HasValue ? MonthStart(phase.ActualStartDate.Value) : (DateOnly?)null;
        var last = MonthStart(phase.ActualEndDate ?? today);
        if (last > MonthStart(today)) last = MonthStart(today);
        for (var i = 0; i < rows.Count; i++)
        {
            if (!ProjectPhaseCashMonthRequest.TryMonth(rows[i].Month, out var month) ||
                month > last || first.HasValue && month < first.Value)
                errors.Add(new($"MonthlyCash[{i}].Month", MessageConstants.ProjectDossier.CashMonthOutsidePhase));
        }
        if (errors.Count > 0) throw new ValidationException(errors);
    }
}
