using Application.Common.Models;
using MediatR;

namespace Application.Handlers.PaymentMilestones.Commands.DeletePaymentMilestone;

public class DeletePaymentMilestoneCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
