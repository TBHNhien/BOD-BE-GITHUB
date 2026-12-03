using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;

public class GetDigitalTransformationRevenueSummaryQuery
    : IRequest<AppResponse<DigitalTransformationRevenueSummaryResponse>>
{
    public DateOnly? From { get; set; }
    public DateOnly? To { get; set; }
    public int? Year { get; set; }
    public int? Quarter { get; set; }
}
