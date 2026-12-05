using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;

public class GetExecutiveManualEntriesQueryHandler(
    IMonthlyMetricSheetRepository sheetRepository,
    IPlannedExpenseRepository plannedExpenseRepository,
    IPaymentMilestoneRepository paymentMilestoneRepository,
    ISaasSubscriptionRepository subscriptionRepository)
    : IRequestHandler<GetExecutiveManualEntriesQuery, AppResponse<ExecutiveManualEntriesResponse>>
{
    public async Task<AppResponse<ExecutiveManualEntriesResponse>> Handle(
        GetExecutiveManualEntriesQuery request, CancellationToken cancellationToken)
    {
        var sheets = await sheetRepository.GetRangeAsync(request.From, request.To, null, cancellationToken);

        return AppResponse<ExecutiveManualEntriesResponse>.Success(new ExecutiveManualEntriesResponse
        {
            Sheets = sheets.Select(MonthlyMetricSheetResponse.From).ToList(),
            PlannedExpenses = await plannedExpenseRepository.GetListForReportingAsync(_ => true, cancellationToken),
            PaymentMilestones = await paymentMilestoneRepository.GetAllAsync<PaymentMilestoneResponse>(
                orderBy: q => q.OrderBy(x => x.DueDate).ThenBy(x => x.Id),
                asNoTracking: true, cancellationToken: cancellationToken),
            Subscriptions = await subscriptionRepository.GetAllAsync<SaasSubscriptionResponse>(
                orderBy: q => q.OrderByDescending(x => x.StartDate).ThenByDescending(x => x.Id),
                asNoTracking: true, cancellationToken: cancellationToken)
        });
    }
}
