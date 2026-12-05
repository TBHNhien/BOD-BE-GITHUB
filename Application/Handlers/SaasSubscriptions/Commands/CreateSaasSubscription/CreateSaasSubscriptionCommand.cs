using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.DTOs;
using MediatR;

namespace Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;

public class CreateSaasSubscriptionCommand : SaasSubscriptionWriteRequest, IRequest<AppResponse<SaasSubscriptionResponse>>;
