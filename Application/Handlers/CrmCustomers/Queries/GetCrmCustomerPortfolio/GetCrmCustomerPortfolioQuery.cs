using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using MediatR;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;

public class GetCrmCustomerPortfolioQuery : IRequest<AppResponse<CrmCustomerPortfolioResponse>>
{
    public string? Q { get; set; }
    public int? Year { get; set; }
    public ulong? IndustryId { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Status { get; set; }
    public bool? ExcludeDraft { get; set; }
    public bool? IsCustomer { get; set; }
    public bool? IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
