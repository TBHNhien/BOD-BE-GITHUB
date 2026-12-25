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
    public static bool IsRevenueAccepted(ProjectPhase phase, DateOnly cutoff, DateOnly? from = null) =>
        !phase.IsGeneralFinance
        && phase.Status == ProjectPhaseStatus.ACCEPTED
        && phase.ActualAcceptanceDate.HasValue
        && phase.ActualAcceptanceDate.Value <= cutoff
        && (!from.HasValue || phase.ActualAcceptanceDate.Value >= from.Value);

    public static decimal? AcceptedPhaseRevenue(ProjectPhase phase, DateOnly cutoff, DateOnly? from = null) =>
        IsRevenueAccepted(phase, cutoff, from) ? phase.AllocatedValue : null;

    public static ProjectPhaseFinance? Phase(ProjectPhase phase, DateOnly date)
    {
        var acceptedRevenue = AcceptedPhaseRevenue(phase, date);
        if (phase.UsesReceiptFinance)
        {
            var receipt = ReceiptSnapshot(phase);
            if (receipt == null && !acceptedRevenue.HasValue) return null;
            var receiptDate = receipt == null ? null : AllocationDate(phase);
            var receiptVisible = receipt != null && (date >= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) || receiptDate <= date);
            return new ProjectPhaseFinance
            {
                Id = receipt?.Id ?? 0, ProjectId = phase.ProjectId, PhaseId = phase.Id,
                Currency = receipt?.Currency ?? phase.Project?.Currency ?? "VND",
                ReportDate = receipt?.ReportDate ?? phase.ActualAcceptanceDate ?? date,
                ReceiptDate = receipt?.ReceiptDate, RecordedAt = receipt?.RecordedAt ?? default,
                CreatedByUserId = receipt?.CreatedByUserId ?? 0,
                ProjectRevision = receipt?.ProjectRevision ?? phase.Project?.Revision ?? 0,
                LastManualUpdatedAt = receipt?.RecordedAt, LastManualUpdatedByUserId = receipt?.CreatedByUserId,
                UpdateOrigin = receipt?.UpdateOrigin ?? ProjectFinanceUpdateOrigin.MANUAL,
                ChangeSetId = receipt?.ChangeSetId, Notes = receipt?.Notes,
                RecognizedRevenueCumulative = acceptedRevenue,
                ReceivedAmountCumulative = receiptVisible ? receipt!.ReceivedAmountCumulative : null,
                SourceDates = new()
                {
                    ["recognizedRevenueCumulative"] = phase.ActualAcceptanceDate,
                    ["receivedAmountCumulative"] = receiptDate
                }
            };
        }
        var all = phase.Finances.Where(f => f.ReportDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))).ToList();
        var rows = LegacyMetricRows(all).ToList();
        if (all.Count == 0)
        {
            if (!acceptedRevenue.HasValue) return null;
            return new ProjectPhaseFinance
            {
                ProjectId = phase.ProjectId,
                PhaseId = phase.Id,
                ReportDate = phase.ActualAcceptanceDate ?? date,
                Currency = phase.Project?.Currency ?? "VND",
                ProjectRevision = phase.Project?.Revision ?? 0,
                RecognizedRevenueCumulative = acceptedRevenue,
                SourceDates = new()
                {
                    ["recognizedRevenueCumulative"] = phase.ActualAcceptanceDate
                }
            };
        }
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
            var key = JsonNamingPolicy.CamelCase.ConvertName(name);
            if (name == nameof(ProjectPhaseFinance.RecognizedRevenueCumulative))
            {
                result.SourceDates[key] = phase.ActualAcceptanceDate;
                result.RecognizedRevenueCumulative = acceptedRevenue;
                continue;
            }
            else
            {
                result.SourceDates[key] = phase.ActualEndDate;
            }
            var row = rows.FirstOrDefault(f => f.ChangedFields.Contains(name) && (!IsCash(name) || f.ReportDate <= date));
            Set(result, name, row == null ? null : get(row));
            if (IsCash(name)) result.SourceDates[key] = row?.ReportDate;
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
    public static ProjectPhaseFinance? ReceiptSnapshot(ProjectPhase phase) => phase.Finances
        .Where(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.PHASE_RECEIPT)
        .OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.ProjectRevision).ThenByDescending(f => f.Id).FirstOrDefault();
    private static DateOnly? AllocationDate(ProjectPhase phase) => phase.UsesReceiptFinance
        ? ReceiptSnapshot(phase)?.ReceiptDate
            ?? phase.AcceptedDate
            ?? phase.ActualEndDate
            ?? phase.ActualStartDate
            ?? phase.PlannedEndDate
            ?? phase.PlannedStartDate
            ?? phase.Project?.StartDate
            ?? ReceiptSnapshot(phase)?.ReportDate
        : phase.ActualEndDate
            ?? phase.AcceptedDate
            ?? phase.ActualStartDate
            ?? phase.PlannedEndDate
            ?? phase.PlannedStartDate
            ?? phase.Project?.StartDate;
    public static bool Participates(ProjectPhase phase, DateOnly date) =>
        date >= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) || AllocationDate(phase) <= date;
    public static DateOnly CostEffectiveDate(ProjectCostBreakdown c) => c.ReportDate ?? DateOnly.FromDateTime(c.RecordedAt.AddHours(7));
    public static ProjectCostBreakdown? LatestCost(Project p, DateOnly date) => p.CostBreakdowns
        .Where(c => CostEffectiveDate(c) <= date).OrderByDescending(CostEffectiveDate)
        .ThenByDescending(c => c.RecordedAt).ThenByDescending(c => c.ProjectRevision).ThenByDescending(c => c.Id).FirstOrDefault();
    public static decimal? EffectiveInfraCloud(ProjectCostBreakdown? c, ProjectSuggestedCost? suggestedCost) =>
        c?.InfraCloud ?? suggestedCost?.InfraCloudSuggested;
    public static decimal? EffectiveOperations(ProjectCostBreakdown? c, ProjectSuggestedCost? suggestedCost) =>
        c?.Operations ?? suggestedCost?.OperationsSuggested;
    public static decimal? CostTotal(ProjectCostBreakdown? c, ProjectSuggestedCost? suggestedCost = null) => c == null ? null : SumComplete(
        [c.Personnel, EffectiveInfraCloud(c, suggestedCost), c.EquipmentIot, c.Outsource, EffectiveOperations(c, suggestedCost), c.Other]);
    /// <summary>The commission is paid once, on the day the project starts.</summary>
    public static DateOnly? CommissionDate(Project p) => p.ActualStartDate ?? p.StartDate;
    public static decimal? Commission(Project p, DateOnly date) => CommissionDate(p) <= date ? p.CommissionAmount : null;
    public static decimal? PhaseReceivable(ProjectPhase phase, DateOnly date)
    {
        // Existing net recognized revenue remains an explicit legacy source until the receipt is confirmed.
        if (!Participates(phase, date)) return null;
        var received = phase.UsesReceiptFinance
            ? Phase(phase, date)?.ReceivedAmountCumulative
            : LegacyMetricRows(phase.Finances.Where(f => f.ReportDate <= DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))))
                .FirstOrDefault(f => f.ChangedFields.Contains(nameof(ProjectPhaseFinance.RecognizedRevenueCumulative)))
                ?.RecognizedRevenueCumulative;
        return phase.AllocatedValue - received;
    }
    private static IOrderedEnumerable<ProjectPhaseFinance> LegacyMetricRows(IEnumerable<ProjectPhaseFinance> rows) => rows
        .Where(f => !ProjectPhaseMonthlyCash.IsMonthly(f))
        .OrderByDescending(f => f.ReportDate).ThenByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id);
    private static bool IsCash(string name) => name is nameof(ProjectPhaseFinance.ReceivedAmountCumulative) or nameof(ProjectPhaseFinance.PaidCostCumulative);
    public static ProjectFinance ProjectForPeriod(Project p, DateOnly from, DateOnly to)
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        if (to > today) to = today;
        return Aggregate(p, to, from);
    }
    public static ProjectFinance Project(Project p, DateOnly date, ProjectSuggestedCost? suggestedCost = null) =>
        Aggregate(p, date, null, suggestedCost);
    private static ProjectFinance Aggregate(Project p, DateOnly date, DateOnly? from, ProjectSuggestedCost? suggestedCost = null)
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
            if (name == nameof(ProjectPhaseFinance.ActualCostCumulative)) continue;
            var key = JsonNamingPolicy.CamelCase.ConvertName(name);
            if (name == nameof(ProjectPhaseFinance.RecognizedRevenueCumulative))
            {
                var acceptedPhases = p.Phases.Where(ph => IsRevenueAccepted(ph, date, from)).ToList();
                output.ExpectedPhaseCounts[key] = acceptedPhases.Count;
                output.KnownPhaseCounts[key] = acceptedPhases.Count(ph => ph.AllocatedValue.HasValue);
                decimal? acceptedTotal = acceptedPhases.Any(ph => ph.AllocatedValue.HasValue)
                    ? acceptedPhases.Sum(ph => ph.AllocatedValue ?? 0m)
                    : null;
                CheckTotal(acceptedTotal);
                totals[name] = acceptedTotal;
                output.SourceDates[key] = acceptedPhases.Select(ph => ph.ActualAcceptanceDate).Min();
                continue;
            }
            // A general row contributes only metrics explicitly reported; it is not a missing real phase.
            var eligible = values.Where(v => !v.phase.IsGeneralFinance || v.phase.Finances.Any(f => f.ChangedFields.Contains(name)));
            if (!IsCash(name))
                eligible = eligible.Where(v => from.HasValue
                    ? AllocationDate(v.phase) >= from && AllocationDate(v.phase) <= date
                    : Participates(v.phase, date));
            var scoped = eligible.ToList();
            output.ExpectedPhaseCounts[key] = scoped.Count;
            if (IsCash(name) && from.HasValue)
            {
                var isReceived = name == nameof(ProjectPhaseFinance.ReceivedAmountCumulative);
                var periodValues = scoped.Select(v =>
                {
                    if (v.phase.UsesReceiptFinance)
                    {
                        var inPeriod = AllocationDate(v.phase) >= from && AllocationDate(v.phase) <= date;
                        return (included: inPeriod, isLegacy: false, value: inPeriod && v.finance != null ? get(v.finance) : null,
                            currency: v.finance?.Currency, sourceDate: AllocationDate(v.phase));
                    }
                    var rows = ProjectPhaseMonthlyCash.Active(v.phase, date)
                        .Where(row => row.ReportDate >= ProjectPhaseMonthlyCash.MonthStart(from.Value)).ToList();
                    var value = SumComplete(rows.Select(get));
                    // Legacy gross receipts cannot be added to the new net receipt series.
                    if (isReceived && p.ReceiptsIncludeVat) value = null;
                    return (included: rows.Count > 0, isLegacy: true, value, currency: rows.FirstOrDefault()?.Currency,
                        sourceDate: rows.Select(row => (DateOnly?)row.ReportDate).Max());
                }).Where(v => v.included).ToList();
                output.KnownPhaseCounts[key] = periodValues.Count(v => v.value.HasValue);
                if (isReceived)
                {
                    if (p.ReceiptsIncludeVat && periodValues.Any(v => v.isLegacy))
                    {
                        totals[name] = null;
                        output.SourceDates[key] = null;
                    }
                    else
                    {
                        var knownPeriod = periodValues.Where(v => v.value.HasValue).ToList();
                        totals[name] = knownPeriod.Count == 0 || knownPeriod.Any(v => v.currency != p.Currency)
                            ? null
                            : knownPeriod.Sum(v => v.value!.Value);
                        output.SourceDates[key] = knownPeriod.Select(v => v.sourceDate).Max();
                    }
                }
                else
                {
                    totals[name] = periodValues.Any(v => v.currency != p.Currency) ? null : SumComplete(periodValues.Select(v => v.value));
                    output.SourceDates[key] = periodValues.Select(v => v.sourceDate).Max();
                }
                CheckTotal(totals[name]);
                continue;
            }
            if (name == nameof(ProjectPhaseFinance.ReceivedAmountCumulative))
            {
                if (p.ReceiptsIncludeVat && scoped.Any(v => !v.phase.UsesReceiptFinance))
                {
                    output.KnownPhaseCounts[key] = scoped.Count(v => v.phase.UsesReceiptFinance && v.finance?.ReceivedAmountCumulative != null);
                    totals[name] = null;
                    continue;
                }
                var known = scoped.Where(v => v.finance != null && get(v.finance).HasValue).ToList();
                output.KnownPhaseCounts[key] = known.Count;
                var mixedReceived = known.Any(v => v.finance!.Currency != p.Currency);
                decimal? receivedTotal = known.Count > 0 && !mixedReceived
                    ? known.Sum(v => get(v.finance!)!.Value) : null;
                CheckTotal(receivedTotal);
                totals[name] = receivedTotal;
                output.SourceDates[key] = known.Select(v => v.finance!.SourceDates.GetValueOrDefault(key)).Min();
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
        // Project costs have one source. A total cost snapshot cannot establish a monthly cash expense.
        var cost = LatestCost(p, date);
        output.ActualCostCumulative = from.HasValue ? null : CostTotal(cost, suggestedCost) + (Commission(p, date) ?? 0m);
        CheckTotal(output.ActualCostCumulative);
        output.SourceDates["actualCostCumulative"] = from.HasValue ? null : cost?.ReportDate;
        output.KnownPhaseCounts.Remove("actualCostCumulative");
        output.ExpectedPhaseCounts.Remove("actualCostCumulative");
        output.EstimatedRemainingCost = totals[nameof(ProjectPhaseFinance.EstimatedRemainingCost)];
        output.RecognizedRevenueCumulative = totals[nameof(ProjectPhaseFinance.RecognizedRevenueCumulative)];
        output.ReceivedAmountCumulative = totals[nameof(ProjectPhaseFinance.ReceivedAmountCumulative)];
        output.PaidCostCumulative = totals[nameof(ProjectPhaseFinance.PaidCostCumulative)];
        output.ForecastPnL = output.ContractRevenue - output.ActualCostCumulative - output.EstimatedRemainingCost;
        output.SourceDatesJson = JsonSerializer.Serialize(output.SourceDates);
        output.RecordedAt = values.Where(v => v.finance != null).Select(v => v.finance!.LastManualUpdatedAt ?? v.finance.RecordedAt)
            .Append(cost?.RecordedAt ?? default).Max();
        return output;
    }
    private static void CheckTotal(decimal? total)
    {
        if (total > 99_999_999_999_999_999.99m) throw new ProjectDossierException(400, MessageConstants.ProjectDossier.FinancialTotalTooLarge);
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
