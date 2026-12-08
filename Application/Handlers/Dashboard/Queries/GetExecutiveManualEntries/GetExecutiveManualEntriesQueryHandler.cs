using Application.Common.Models;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Handlers.MonthlyMetrics;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;

public class GetExecutiveManualEntriesQueryHandler(
    IMonthlyMetricSheetRepository sheetRepository,
    ICompanyExpenseRepository companyExpenseRepository,
    ICompanyExpenseCategoryRepository companyExpenseCategoryRepository,
    IPlannedExpenseRepository plannedExpenseRepository,
    IPaymentMilestoneRepository paymentMilestoneRepository,
    ISaasSubscriptionRepository subscriptionRepository)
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
        MonthlyCostTotal.Apply(sheets, expenses
            .GroupBy(x => x.PeriodStart)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount.GetValueOrDefault())));

        var personnelCategoryIds = await MonthlyPersonnelCostTotal.GetPersonnelCategoryIdsAsync(
            companyExpenseCategoryRepository, cancellationToken);
        var personnelExpenseByMonth = personnelCategoryIds.Count == 0
            ? new Dictionary<DateOnly, decimal>()
            : expenses
                .Where(x => personnelCategoryIds.Contains(x.CategoryId))
                .GroupBy(x => x.PeriodStart)
                .ToDictionary(g => g.Key, g => g.Sum(x => x.Amount.GetValueOrDefault()));
        MonthlyPersonnelCostTotal.Apply(sheets, personnelExpenseByMonth);

        return AppResponse<ExecutiveManualEntriesResponse>.Success(new ExecutiveManualEntriesResponse
        {
            Sheets = sheets,
            PlannedExpenses = await plannedExpenseRepository.GetListForReportingAsync(_ => true, cancellationToken),
            PaymentMilestones = await paymentMilestoneRepository.GetAllAsync<PaymentMilestoneResponse>(
                orderBy: q => q.OrderBy(x => x.DueDate).ThenBy(x => x.Id),
                asNoTracking: true, cancellationToken: cancellationToken),
            Subscriptions = await subscriptionRepository.GetListForReportingAsync(_ => true, cancellationToken)
        });
    }
}
