using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;
using Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;
using Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;

namespace Application.Interfaces.Services;

public interface ICrmQueryService
{
    Task<CrmFunnelResponse> GetFunnelAsync(
        GetCrmFunnelQuery query,
        CancellationToken cancellationToken = default);

    Task<CrmStatusBreakdownResponse> GetStatusBreakdownAsync(
        GetCrmStatusBreakdownQuery query,
        CancellationToken cancellationToken = default);

    /// <param name="searchContacts">Also match the representative and the contact people: name, phone and email.</param>
    Task<CrmCustomerPortfolioResponse> GetCustomerPortfolioAsync(
        GetCrmCustomerPortfolioQuery query,
        bool searchContacts = false,
        CancellationToken cancellationToken = default);

    Task<CrmCustomer360Response?> GetCustomer360Async(
        ulong customerId,
        CancellationToken cancellationToken = default);
}
