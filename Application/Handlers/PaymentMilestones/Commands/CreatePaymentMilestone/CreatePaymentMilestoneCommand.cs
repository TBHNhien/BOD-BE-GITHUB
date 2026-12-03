using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.CreatePaymentMilestone;

public class CreatePaymentMilestoneCommand : PaymentMilestoneWriteRequest, IRequest<AppResponse<PaymentMilestoneResponse>>;
