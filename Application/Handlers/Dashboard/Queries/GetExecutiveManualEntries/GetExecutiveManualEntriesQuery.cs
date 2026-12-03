using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Handlers.SaasSubscriptions.DTOs;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;

/// <summary>
/// Everything users entered by hand that the executive dashboards read, in one call and under the
/// dashboard permission, so a viewer does not need the data-entry permissions.
/// </summary>
public record GetExecutiveManualEntriesQuery(DateOnly From, DateOnly To)
    : IRequest<AppResponse<ExecutiveManualEntriesResponse>>;

public class ExecutiveManualEntriesResponse
{
    /// <summary>Monthly sheets between From and To.</summary>
    public List<MonthlyMetricSheetResponse> Sheets { get; set; } = [];
    /// <summary>All planned expenses, because upcoming and overdue items lie outside the selected period.</summary>
    public List<PlannedExpenseResponse> PlannedExpenses { get; set; } = [];
    public List<PaymentMilestoneResponse> PaymentMilestones { get; set; } = [];
    public List<SaasSubscriptionResponse> Subscriptions { get; set; } = [];
}
