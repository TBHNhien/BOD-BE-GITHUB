using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.CompanyExpenses;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Handlers.MonthlyMetrics;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Handlers.Projects.Services;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;

public class GetExecutiveManualEntriesQueryHandler(
    IMonthlyMetricSheetRepository sheetRepository,
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    ISaasSubscriptionRepository subscriptionRepository,
    IProjectRepository projectRepository,
    IDateTimeService dateTimeService)
    : IRequestHandler<GetExecutiveManualEntriesQuery, AppResponse<ExecutiveManualEntriesResponse>>
{
    public async Task<AppResponse<ExecutiveManualEntriesResponse>> Handle(
        GetExecutiveManualEntriesQuery request, CancellationToken cancellationToken)
    {
        var sheets = (await sheetRepository.GetRangeAsync(request.From, request.To, null, cancellationToken))
            .Select(MonthlyMetricSheetResponse.From).ToList();

        // Monthly company expenses only: a yearly expense has no month to belong to.
        var expenses = await companyExpenseRepository.GetAllAsync(
            selector: x => new { x.PeriodStart, x.CategoryId, x.Amount },
            predicate: new CompanyExpenseFilter
            {
                FromDate = request.From,
                ToDate = request.To,
                PeriodType = ExpensePeriodType.MONTH,
                HasAmount = true
            }.GetPredicate(),
            asNoTracking: true,
            cancellationToken: cancellationToken);
        var commissionCategoryIds = (await companyExpenseCategoryRepository.GetForReportingAsync(cancellationToken))
            .Where(CompanyCommission.IsCategory).Select(x => x.Id).ToHashSet();
        var costByMonth = expenses
            .Where(x => !commissionCategoryIds.Contains(x.CategoryId))
            .GroupBy(x => x.PeriodStart)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount.GetValueOrDefault()));
        var commissionByMonth = await CompanyCommission.LoadByMonthAsync(
            projectRepository, subscriptionRepository, request.From, request.To, cancellationToken);
        foreach (var (month, commission) in commissionByMonth)
            costByMonth[month] = costByMonth.GetValueOrDefault(month) + commission;
        MonthlyCostTotal.Apply(sheets, costByMonth);

        var personnelCategoryIds = await MonthlyPersonnelCostTotal.GetPersonnelCategoryIdsAsync(
            companyExpenseCategoryRepository, cancellationToken);
        var personnelExpenseByMonth = personnelCategoryIds.Count == 0
            ? new Dictionary<DateOnly, decimal>()
            : expenses
                .Where(x => personnelCategoryIds.Contains(x.CategoryId))
                .GroupBy(x => x.PeriodStart)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount.GetValueOrDefault()));
        MonthlyPersonnelCostTotal.Apply(sheets, personnelExpenseByMonth);

        var revenueByMonth = await ComputeRevenueByMonthAsync(sheets, request.From, request.To, cancellationToken);
        MonthlyRevenueTotal.Apply(sheets, revenueByMonth);
        // Tạm thời comment tự tính thuế 20% — trả về đúng taxAmount nhập tay theo từng tháng (toàn bộ thuế công ty).
        // MonthlyTaxAmount.Apply(sheets, revenueByMonth, costByMonth);

        return AppResponse<ExecutiveManualEntriesResponse>.Success(new ExecutiveManualEntriesResponse
        {
            Sheets = sheets,
            Subscriptions = await subscriptionRepository.GetListForReportingAsync(_ => true, cancellationToken)
        });
    }

    private async Task<Dictionary<DateOnly, decimal>> ComputeRevenueByMonthAsync(
        List<MonthlyMetricSheetResponse> sheets,
        DateOnly fromMonth,
        DateOnly toMonth,
        CancellationToken cancellationToken)
    {
        var revenueByMonth = new Dictionary<DateOnly, decimal>();
        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var toMonthEnd = new DateOnly(toMonth.Year, toMonth.Month, DateTime.DaysInMonth(toMonth.Year, toMonth.Month));
        var cutoff = toMonthEnd > today ? today : toMonthEnd;
        if (fromMonth > cutoff)
            return revenueByMonth;

        var projects = await projectRepository.GetDashboardProjectsAsync(
            ProjectReportingScope.InPeriod(fromMonth, cutoff)
                .AndAlso(ProjectReportingScope.DashboardSegment(null))
                .AndAlso(p => p.Currency == "VND"),
            cancellationToken);

        foreach (var project in projects)
        {
            foreach (var phase in project.Phases)
            {
                if (ProjectFinancials.AcceptedPhaseRevenue(phase, cutoff, fromMonth) is { } phaseRevenue)
                {
                    var acceptedDate = phase.ActualAcceptanceDate!.Value;
                    var monthKey = new DateOnly(acceptedDate.Year, acceptedDate.Month, 1);
                    revenueByMonth[monthKey] = revenueByMonth.GetValueOrDefault(monthKey) + phaseRevenue;
                }
            }
        }

        var saasSubs = await subscriptionRepository.GetAllAsync(
            selector: s => new { s.StartDate, s.EndDate, s.Status, s.Mrr },
            predicate: s => s.Mrr.HasValue
                && (s.ProductId == null || (s.Product != null && s.Product.DeletedAt == null))
                && (s.PartnerId == null || (s.Partner != null && s.Partner.DeletedAt == null && s.Partner.Status.ToUpper() != "DRAFT"))
                && s.StartDate <= cutoff
                && (s.EndDate == null || s.EndDate >= fromMonth),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var cursor = new DateOnly(fromMonth.Year, fromMonth.Month, 1);
        var lastMonth = new DateOnly(cutoff.Year, cutoff.Month, 1);
        while (cursor <= lastMonth)
        {
            var monthStart = cursor;
            var monthEnd = new DateOnly(cursor.Year, cursor.Month, DateTime.DaysInMonth(cursor.Year, cursor.Month));
            var effectiveEnd = monthEnd > cutoff ? cutoff : monthEnd;

            decimal monthSaas = 0m;
            foreach (var s in saasSubs)
            {
                var revenueGenerating =
                    s.StartDate <= effectiveEnd
                    && (!s.EndDate.HasValue || s.EndDate.Value >= monthStart)
                    && (s.Status.IsOperational() || (s.EndDate.HasValue && s.EndDate.Value >= monthStart));
                if (revenueGenerating)
                    monthSaas += s.Mrr!.Value;
            }

            if (monthSaas > 0m)
                revenueByMonth[monthStart] = revenueByMonth.GetValueOrDefault(monthStart) + monthSaas;

            cursor = cursor.AddMonths(1);
        }

        foreach (var sheet in sheets)
        {
            if (sheet.Section != MonthlyMetricSection.FINANCE || sheet.PeriodStart > lastMonth)
                continue;

            var manual = sheet.Values.GetValueOrDefault("revenueTraining")
                + sheet.Values.GetValueOrDefault("revenueOther");
            if (manual > 0m)
                revenueByMonth[sheet.PeriodStart] = revenueByMonth.GetValueOrDefault(sheet.PeriodStart) + manual;
        }

        return revenueByMonth;
    }
}
