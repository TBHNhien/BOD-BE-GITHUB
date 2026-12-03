using Application.Common.Models;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.DeleteDigitalTransformationRevenue;

public class DeleteDigitalTransformationRevenueCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
