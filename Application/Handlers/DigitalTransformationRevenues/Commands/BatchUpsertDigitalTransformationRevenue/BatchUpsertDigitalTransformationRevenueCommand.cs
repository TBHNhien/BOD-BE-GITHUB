using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.BatchUpsertDigitalTransformationRevenue;

public class BatchUpsertDigitalTransformationRevenueCommand
    : IRequest<AppResponse<DigitalTransformationRevenueBatchResultDto>>
{
    public List<DigitalTransformationRevenueBatchItemDto> Items { get; set; } = [];
}

public class DigitalTransformationRevenueBatchItemDto
{
    public ulong ProvinceId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public decimal? Revenue { get; set; }
    public string? Notes { get; set; }
}
