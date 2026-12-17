using System.Linq.Expressions;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Interfaces.Repositories.Business;

public interface IMonthlyMetricSheetRepository : IBaseRepository<MonthlyMetricSheet>
{
    /// <summary>Loads the tracked sheet with its values and locks the row until the transaction ends.</summary>
    Task<MonthlyMetricSheet?> GetForUpdateAsync(
        DateOnly periodStart, MonthlyMetricSection section, CancellationToken cancellationToken);

    /// <summary>Flags the sheet as changed so its last-modified stamp is refreshed on save.</summary>
    void MarkModified(MonthlyMetricSheet sheet);

    Task<List<MonthlyMetricSheet>> GetRangeAsync(
        DateOnly from, DateOnly to, MonthlyMetricSection? section, CancellationToken cancellationToken);

    /// <summary>Returns the latest (maximum PeriodStart) value for each requested metric code within a section.</summary>
    Task<Dictionary<string, decimal>> GetLatestValuesByMetricCodesAsync(
        MonthlyMetricSection section,
        IReadOnlyCollection<string> metricCodes,
        CancellationToken cancellationToken);
}

public interface IPlannedExpenseRepository : IBaseRepository<PlannedExpense>
{
    Task<PlannedExpense?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);

    /// <summary>Reads expenses with their category, including a category that was later deleted.</summary>
    Task<List<PlannedExpenseResponse>> GetListForReportingAsync(
        Expression<Func<PlannedExpense, bool>> predicate, CancellationToken cancellationToken);
}

public interface IPaymentMilestoneRepository : IBaseRepository<PaymentMilestone>
{
    Task<PaymentMilestone?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
}

public interface ISaasSubscriptionRepository : IBaseRepository<SaasSubscription>
{
    Task<SaasSubscription?> GetForUpdateAsync(ulong id, CancellationToken cancellationToken);
    Task<List<SaasSubscription>> GetProjectLinksForUpdateAsync(
        ulong projectId, ulong[] subscriptionIds, CancellationToken cancellationToken);

    /// <summary>Reads subscriptions with their partner, product and category (including links that were later deleted).</summary>
    Task<List<SaasSubscriptionResponse>> GetListForReportingAsync(
        Expression<Func<SaasSubscription, bool>> predicate, CancellationToken cancellationToken);

    /// <summary>Reads paged subscriptions with their partner, product and category (including links that were later deleted).</summary>
    Task<IPaginate<SaasSubscriptionResponse>> GetPagedForReportingAsync(
        Expression<Func<SaasSubscription, bool>> predicate, int page, int pageSize, CancellationToken cancellationToken);

    Task<Partner?> GetPartnerByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken);
    Task<Product?> GetProductByIdIncludingDeletedAsync(ulong id, CancellationToken cancellationToken);
}
