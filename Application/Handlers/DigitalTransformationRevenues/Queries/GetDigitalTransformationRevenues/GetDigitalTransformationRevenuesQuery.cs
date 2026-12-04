using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;

public class GetDigitalTransformationRevenuesQuery
    : IRequest<AppResponse<List<DigitalTransformationRevenueResponse>>>
{
    public ulong? ProvinceId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public string? Q { get; set; }
}
