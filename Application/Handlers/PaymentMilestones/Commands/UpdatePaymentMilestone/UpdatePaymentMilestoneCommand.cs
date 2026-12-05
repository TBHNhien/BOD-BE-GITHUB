using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.PaymentMilestones.DTOs;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.UpdatePaymentMilestone;

public class UpdatePaymentMilestoneCommand : PaymentMilestoneWriteRequest, IRequest<AppResponse<PaymentMilestoneResponse>>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
