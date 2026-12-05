using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.CreateDigitalTransformationRevenue;

public class CreateDigitalTransformationRevenueCommand
    : IRequest<AppResponse<DigitalTransformationRevenueCreatedResponse>>
{
    public ulong ProvinceId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public decimal Revenue { get; set; }
    public string? Notes { get; set; }
}
