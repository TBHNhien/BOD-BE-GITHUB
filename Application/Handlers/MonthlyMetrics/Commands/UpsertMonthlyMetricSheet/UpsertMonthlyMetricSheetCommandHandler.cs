using System.Net;
using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.MonthlyMetrics.Commands.UpsertMonthlyMetricSheet;

public class UpsertMonthlyMetricSheetCommandHandler(
    IMonthlyMetricSheetRepository repository,
    IOrgUnitRepository orgUnitRepository,
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpsertMonthlyMetricSheetCommand, AppResponse<MonthlyMetricSheetResponse>>
{
    public async Task<AppResponse<MonthlyMetricSheetResponse>> Handle(
        UpsertMonthlyMetricSheetCommand request, CancellationToken cancellationToken)
    {
        var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var entered = request.Values
                .Where(x => x.Value.HasValue)
                .ToDictionary(x => x.Key, x => x.Value!.Value, StringComparer.Ordinal);
            if (request.Section == MonthlyMetricSection.HR_METRICS)
                MonthlyHeadcount.Apply(entered);
            var hasContent = entered.Count > 0 || request.Notes != null || request.ClosingStatus != null;

            var incomingDeptIds = request.Section == MonthlyMetricSection.HR_METRICS
                ? ExtractOrgUnitIds(entered.Keys)
                : [];

            var sheet = await repository.GetForUpdateAsync(request.PeriodStart, request.Section, ct);
            var previousDeptIds = request.Section == MonthlyMetricSection.HR_METRICS && sheet != null
                ? ExtractOrgUnitIds(sheet.Values.Select(v => v.MetricCode))
                : [];

            var affectedDeptIds = previousDeptIds.Union(incomingDeptIds).ToHashSet();
            List<OrgUnit> affectedOrgUnits = [];

            if (affectedDeptIds.Count > 0)
            {
                affectedOrgUnits = await orgUnitRepository.GetAllAsync(
                    predicate: x => affectedDeptIds.Contains(x.Id),
                    cancellationToken: ct);

                if (incomingDeptIds.Count > 0)
                {
                    var foundIds = affectedOrgUnits.Select(x => x.Id).ToHashSet();
                    var missingIds = incomingDeptIds.Where(id => !foundIds.Contains(id)).Order().ToList();
                    if (missingIds.Count > 0)
                    {
                        return AppResponse<MonthlyMetricSheetResponse>.Fail(
                            $"Organization unit(s) not found: {string.Join(", ", missingIds)}.",
                            statusCode: HttpStatusCode.BadRequest);
                    }
                }
            }

            MonthlyMetricSheetResponse response;
            if (sheet == null)
            {
                if (!hasContent)
                    return AppResponse<MonthlyMetricSheetResponse>.Success(
                        MonthlyMetricSheetResponse.Empty(request.PeriodStart, request.Section));

                sheet = new MonthlyMetricSheet { PeriodStart = request.PeriodStart, Section = request.Section };
                repository.Add(sheet);
            }

            if (!hasContent)
            {
                // Clearing every field returns the section to "not entered".
                repository.Remove(sheet);
                await repository.SaveChangesAsync(ct);
                response = MonthlyMetricSheetResponse.Empty(request.PeriodStart, request.Section);
            }
            else
            {
                sheet.ClosingStatus = request.ClosingStatus;
                sheet.Notes = request.Notes;

                foreach (var stale in sheet.Values.Where(x => !entered.ContainsKey(x.MetricCode)).ToList())
                    sheet.Values.Remove(stale);
                foreach (var (code, amount) in entered)
                {
                    var existing = sheet.Values.FirstOrDefault(x => x.MetricCode == code);
                    if (existing == null)
                        sheet.Values.Add(new MonthlyMetricValue { MetricCode = code, Value = amount });
                    else
                        existing.Value = amount;
                }

                // A change to the figures alone must still refresh who last saved the section.
                repository.MarkModified(sheet);
                await repository.SaveChangesAsync(ct);
                response = MonthlyMetricSheetResponse.From(sheet);
            }

            // Sync each affected org_unit.headcount to the latest (maximum PeriodStart) recorded dept:{id} month.
            if (affectedOrgUnits.Count > 0)
            {
                var affectedCodes = affectedOrgUnits
                    .Select(u => MonthlyMetricCatalog.OrgUnitMetricCode(u.Id))
                    .ToList();
                var latestByCode = await repository.GetLatestValuesByMetricCodesAsync(
                    MonthlyMetricSection.HR_METRICS, affectedCodes, ct);

                var anyUpdated = false;
                foreach (var unit in affectedOrgUnits)
                {
                    var code = MonthlyMetricCatalog.OrgUnitMetricCode(unit.Id);
                    if (latestByCode.TryGetValue(code, out var latestHeadcount))
                    {
                        var headcount = (int)latestHeadcount;
                        if (unit.Headcount != headcount)
                        {
                            unit.Headcount = headcount;
                            anyUpdated = true;
                        }
                    }
                }

                if (anyUpdated)
                    await repository.SaveChangesAsync(ct);
            }

            return AppResponse<MonthlyMetricSheetResponse>.Success(response);
        }, cancellationToken: cancellationToken);

        if (result.Result && result.Data != null && request.Section == MonthlyMetricSection.FINANCE)
            MonthlyTaxAmount.ApplyToValues(result.Data.Values);

        if (result.Result && result.Data != null && request.Section == MonthlyMetricSection.PERSONNEL_COST)
        {
            var personnelExpenseByMonth = await MonthlyPersonnelCostTotal.LoadByMonthAsync(
                companyExpenseRepository, companyExpenseCategoryRepository,
                request.PeriodStart, request.PeriodStart, cancellationToken);
            if (personnelExpenseByMonth.TryGetValue(request.PeriodStart, out var total))
                result.Data.Values[MonthlyPersonnelCostTotal.Code] = total;
        }

        return result;
    }

    private static HashSet<ulong> ExtractOrgUnitIds(IEnumerable<string> metricCodes)
    {
        var ids = new HashSet<ulong>();
        foreach (var code in metricCodes)
        {
            if (MonthlyMetricCatalog.TryParseOrgUnitMetricCode(code, out var id))
                ids.Add(id);
        }
        return ids;
    }
}
