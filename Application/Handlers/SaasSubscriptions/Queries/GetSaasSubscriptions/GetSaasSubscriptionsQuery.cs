using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptions;

public record GetSaasSubscriptionsQuery(
    SaasSubscriptionStatus? Status = null,
    ulong? PartnerId = null,
    ulong? ProductId = null,
    ulong? SaasCategoryId = null)
    : IRequest<AppResponse<List<SaasSubscriptionResponse>>>;
