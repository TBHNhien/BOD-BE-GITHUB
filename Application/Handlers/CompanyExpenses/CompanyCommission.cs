using Application.Common.Helpers;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;

namespace Application.Handlers.CompanyExpenses;

/// <summary>
/// The company commission of a month is never typed in. It is the one-off commission of every won deal, entered on
/// the project (including digital transformation) or, for MebiOS, when the opportunity is closed won
/// (saved on its subscription), and booked in the month it starts.
/// Expense rows typed under the commission category by older releases stay in the database but are ignored.
/// </summary>
public static class CompanyCommission
{
    public const string CategoryCode = "COMMISSION";
    public const string CategoryName = "Hoa Hồng";

    /// <summary>The category is user-created, so its code depends on the name it was first given.</summary>
    public static bool IsCategory(CompanyExpenseCategory category) =>
        category.Code.StartsWith(CategoryCode, StringComparison.OrdinalIgnoreCase) ||
        category.Code.Replace('_', '-').StartsWith("HOA-HONG", StringComparison.OrdinalIgnoreCase) ||
        SearchNormalizer.NormalizeName(category.Name).StartsWith("hoa hong", StringComparison.Ordinal);

    public static async Task<Dictionary<DateOnly, decimal>> LoadByMonthAsync(
        IProjectRepository projectRepository,
        ISaasSubscriptionRepository subscriptionRepository,
        DateOnly? from,
        DateOnly? to,
        CancellationToken cancellationToken)
    {
        // Company expenses are reported in VND only.
        var projects = await projectRepository.GetAllAsync(
            selector: x => new { StartDate = x.ActualStartDate ?? x.StartDate, x.CommissionAmount },
            predicate: x => x.CommissionAmount > 0 && x.Currency == "VND",
            asNoTracking: true,
            cancellationToken: cancellationToken);
        var subscriptions = await subscriptionRepository.GetAllAsync(
            selector: x => new { StartDate = (DateOnly?)x.StartDate, x.CommissionAmount },
            predicate: x => x.CommissionAmount > 0,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return projects.Concat(subscriptions)
            .Where(x => x.StartDate.HasValue)
            .GroupBy(x => new DateOnly(x.StartDate!.Value.Year, x.StartDate.Value.Month, 1))
            .Where(g => (!from.HasValue || g.Key >= from.Value) && (!to.HasValue || g.Key <= to.Value))
            .ToDictionary(g => g.Key, g => g.Sum(x => x.CommissionAmount.GetValueOrDefault()));
    }
}
