using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptionsPaged;

public record GetSaasSubscriptionsPagedQuery(
    SaasSubscriptionStatus? Status = null,
    ulong? PartnerId = null,
    ulong? ProductId = null,
    ulong? SaasCategoryId = null,
    string? Search = null,
    int Page = 1,
    int PageSize = AppConstants.DefaultPageSize)
    : IRequest<AppResponse<IPaginate<SaasSubscriptionResponse>>>;
