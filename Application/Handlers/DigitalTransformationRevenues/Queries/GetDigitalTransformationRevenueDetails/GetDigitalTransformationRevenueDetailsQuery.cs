using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueDetails;

public class GetDigitalTransformationRevenueDetailsQuery
    : IRequest<AppResponse<DigitalTransformationRevenueResponse>>
{
    public ulong Id { get; set; }
}
