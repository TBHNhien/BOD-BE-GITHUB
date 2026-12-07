using Application.Common.Constants;
using System.Text.Json;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Handlers.Projects.Services;

// Shared by command rollups and all dashboard consumers. Entries are observations, not additive transactions.
public static class ProjectFinancials
{
    public static readonly IReadOnlyDictionary<string, Func<ProjectPhaseFinance, decimal?>> Metrics =
        new Dictionary<string, Func<ProjectPhaseFinance, decimal?>>
        {
            [nameof(ProjectPhaseFinance.BudgetCost)] = f => f.BudgetCost,
            [nameof(ProjectPhaseFinance.ActualCostCumulative)] = f => f.ActualCostCumulative,
            [nameof(ProjectPhaseFinance.EstimatedRemainingCost)] = f => f.EstimatedRemainingCost,
            [nameof(ProjectPhaseFinance.RecognizedRevenueCumulative)] = f => f.RecognizedRevenueCumulative,
            [nameof(ProjectPhaseFinance.ReceivedAmountCumulative)] = f => f.ReceivedAmountCumulative,
            [nameof(ProjectPhaseFinance.PaidCostCumulative)] = f => f.PaidCostCumulative
        };
    public static void Set(ProjectPhaseFinance f, string field, decimal? value)
    {
        switch (field)
        {
            case nameof(f.BudgetCost): f.BudgetCost = value; break;
            case nameof(f.ActualCostCumulative): f.ActualCostCumulative = value; break;
            case nameof(f.EstimatedRemainingCost): f.EstimatedRemainingCost = value; break;
            case nameof(f.RecognizedRevenueCumulative): f.RecognizedRevenueCumulative = value; break;
            case nameof(f.ReceivedAmountCumulative): f.ReceivedAmountCumulative = value; break;
            case nameof(f.PaidCostCumulative): f.PaidCostCumulative = value; break;
            default: throw new ArgumentOutOfRangeException(nameof(field));
        }
    }
    public static ProjectPhaseFinance? Phase(ProjectPhase phase, DateOnly date)
    {
        var all = phase.Finances.Where(f => f.ReportDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))).ToList();
        var rows = all.Where(f => !ProjectPhaseMonthlyCash.IsMonthly(f))
            .OrderByDescending(f => f.ReportDate).ThenByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).ToList();
        if (all.Count == 0) return null;
        var lastRecorded = all.OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.ProjectRevision).ThenByDescending(f => f.Id).First();
        var last = rows.FirstOrDefault() ?? lastRecorded;
        var result = new ProjectPhaseFinance
        {
            Id = last.Id,
            ProjectId = phase.ProjectId,
            PhaseId = phase.Id,
            ReportDate = last.ReportDate,
            RecordedAt = last.RecordedAt,
            Currency = last.Currency,
            CreatedByUserId = last.CreatedByUserId,
            LastManualUpdatedAt = lastRecorded.RecordedAt,
            LastManualUpdatedByUserId = lastRecorded.CreatedByUserId,
            ProjectRevision = lastRecorded.ProjectRevision,
            ChangeSetId = last.ChangeSetId,
            UpdateOrigin = last.UpdateOrigin,
            Notes = last.Notes
        };
        foreach (var (name, get) in Metrics)
        {
            var row = rows.FirstOrDefault(f => f.ChangedFields.Contains(name) && (!IsCash(name) || f.ReportDate <= date));
            Set(result, name, row == null ? null : get(row));
            result.SourceDates[JsonNamingPolicy.CamelCase.ConvertName(name)] = IsCash(name) ? row?.ReportDate : phase.ActualEndDate;
        }
        if (ProjectPhaseMonthlyCash.HasSource(phase))
        {
            var monthly = ProjectPhaseMonthlyCash.Active(phase, date);
            result.ReceivedAmountCumulative = SumComplete(monthly.Select(row => row.ReceivedAmountCumulative));
            result.PaidCostCumulative = SumComplete(monthly.Select(row => row.PaidCostCumulative));
            var sourceDate = monthly.Select(row => (DateOnly?)row.ReportDate).Max();
            result.SourceDates["receivedAmountCumulative"] = sourceDate;
            result.SourceDates["paidCostCumulative"] = sourceDate;
        }
        return result;
    }
    // ReportDate remains an internal legacy storage detail. Business allocation uses actual completion.
    public static bool Participates(ProjectPhase phase, DateOnly date) =>
        date >= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) ||
        (phase.ActualEndDate.HasValue && phase.ActualEndDate.Value <= date);
    private static bool IsCash(string name) => name is nameof(ProjectPhaseFinance.ReceivedAmountCumulative) or nameof(ProjectPhaseFinance.PaidCostCumulative);
    public static ProjectFinance ProjectForPeriod(Project p, DateOnly from, DateOnly to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        if (to > today) to = today;
        return Aggregate(p, to, from);
    }
    public static ProjectFinance Project(Project p, DateOnly date) => Aggregate(p, date, null);
    private static ProjectFinance Aggregate(Project p, DateOnly date, DateOnly? from)
    {
        var values = p.Phases
            .Select(phase => (phase, finance: Phase(phase, date))).ToList();
        var terms = p.Contract == null ? null : ProjectContractTerms.Resolve(p.Contract, date);
        var totals = new Dictionary<string, decimal?>();
        var output = new ProjectFinance
        {
            ProjectId = p.Id,
            ReportDate = date,
            Currency = p.Currency,
            ContractRevenue = terms?.ContractValue,
            SnapshotSource = ProjectFinanceSnapshotSource.PHASE_ROLLUP,
            ProjectRevision = p.Revision,
            TermsAsOfDate = date
        };
        foreach (var (name, get) in Metrics)
        {
            // A general row contributes only metrics explicitly reported; it is not a missing real phase.
            var scoped = values.Where(v => !v.phase.IsGeneralFinance || v.phase.Finances.Any(f => f.ChangedFields.Contains(name)))
                .Where(v => IsCash(name) || (from.HasValue
                    ? v.phase.ActualEndDate.HasValue && v.phase.ActualEndDate >= from && v.phase.ActualEndDate <= date
                    : Participates(v.phase, date))).ToList();
            var key = JsonNamingPolicy.CamelCase.ConvertName(name);
            output.ExpectedPhaseCounts[key] = scoped.Count;
            if (IsCash(name) && from.HasValue)
            {
                var monthly = scoped.Select(v => (v.phase, rows: ProjectPhaseMonthlyCash.Active(v.phase, date)
                    .Where(row => row.ReportDate >= ProjectPhaseMonthlyCash.MonthStart(from.Value)).ToList()))
                    .Where(v => v.rows.Count > 0).ToList();
                var periodValues = monthly.Select(v => (v.phase, value: SumComplete(v.rows.Select(get)), currency: v.rows[0].Currency)).ToList();
                output.KnownPhaseCounts[key] = periodValues.Count(v => v.value.HasValue);
                totals[name] = periodValues.Any(v => v.currency != p.Currency) ? null : SumComplete(periodValues.Select(v => v.value));
                if (totals[name] > 99_999_999_999_999_999.99m) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.FinancialTotalTooLarge);
                output.SourceDates[key] = monthly.SelectMany(v => v.rows).Select(row => (DateOnly?)row.ReportDate).Max();
                continue;
            }
            output.KnownPhaseCounts[key] = scoped.Count(v => v.finance != null && get(v.finance).HasValue);
            var mixed = scoped.Any(v => v.finance != null && v.finance.Currency != p.Currency);
            decimal? total = scoped.Count > 0 && !mixed && scoped.All(v => v.finance != null && get(v.finance).HasValue)
                ? scoped.Sum(v => get(v.finance!)!.Value) : null;
            if (total > 99_999_999_999_999_999.99m) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.FinancialTotalTooLarge);
            totals[name] = total;
            output.SourceDates[key] = scoped.Where(v => v.finance != null).Select(v => v.finance!.SourceDates.GetValueOrDefault(key)).Min();
        }
        output.BudgetCost = totals[nameof(ProjectPhaseFinance.BudgetCost)];
        output.ActualCostCumulative = totals[nameof(ProjectPhaseFinance.ActualCostCumulative)];
        output.EstimatedRemainingCost = totals[nameof(ProjectPhaseFinance.EstimatedRemainingCost)];
        output.RecognizedRevenueCumulative = totals[nameof(ProjectPhaseFinance.RecognizedRevenueCumulative)];
        output.ReceivedAmountCumulative = totals[nameof(ProjectPhaseFinance.ReceivedAmountCumulative)];
        output.PaidCostCumulative = totals[nameof(ProjectPhaseFinance.PaidCostCumulative)];
        output.ForecastPnL = output.ContractRevenue - output.ActualCostCumulative - output.EstimatedRemainingCost;
        output.SourceDatesJson = JsonSerializer.Serialize(output.SourceDates);
        output.RecordedAt = values.Where(v => v.finance != null).Select(v => v.finance!.LastManualUpdatedAt ?? v.finance.RecordedAt).DefaultIfEmpty().Max();
        return output;
    }
    public static decimal? Collectible(Project p, decimal? value, decimal? tax) => p.ReceiptsIncludeVat ? value + tax : value;
    public static DTOs.ProjectCashCollectionResponse Collection(decimal? total, decimal? received, string currency = "VND", bool includeVat = true)
    {
        var valid = total > 0 && received.HasValue;
        return new(currency, includeVat ? "GROSS_INCLUDING_TAX" : "NET_EXCLUDING_TAX", total, received,
            total.HasValue && received.HasValue ? Math.Max(total.Value - received.Value, 0) : null,
            total.HasValue && received.HasValue ? Math.Max(received.Value - total.Value, 0) : null,
            valid ? received / total * 100 : null, valid,
            valid ? Math.Min(received!.Value, total!.Value) : null,
            valid ? Math.Max(total!.Value - received!.Value, 0) : null);
    }
    public static decimal? SumComplete(IEnumerable<decimal?> source)
    {
        var rows = source.ToList(); return rows.Count > 0 && rows.All(x => x.HasValue) ? rows.Sum(x => x!.Value) : null;
    }
}
