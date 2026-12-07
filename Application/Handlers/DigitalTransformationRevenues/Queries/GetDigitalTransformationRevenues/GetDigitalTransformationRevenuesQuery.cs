using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;

public class GetDigitalTransformationRevenuesQuery
    : IRequest<AppResponse<List<DigitalTransformationProjectItemDto>>>
{
    public ulong? ProvinceId { get; set; }
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public string? Currency { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant(); }
    public string? Q { get; set; }
}
