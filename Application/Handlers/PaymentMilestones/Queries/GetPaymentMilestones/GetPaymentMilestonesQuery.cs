using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Queries.GetPaymentMilestones;

/// <summary>Milestones due between <c>From</c> and <c>To</c> (both inclusive, both optional).</summary>
public record GetPaymentMilestonesQuery(
    DateOnly? From = null,
    DateOnly? To = null,
    PaymentMilestoneStatus? Status = null,
    ulong? ProjectId = null) : IRequest<AppResponse<List<PaymentMilestoneResponse>>>;
