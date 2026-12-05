using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationRevenue;

public class UpdateDigitalTransformationRevenueCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public ulong ProvinceId { get; set; }
    public DateOnly PeriodStart { get; set; }
    public decimal Revenue { get; set; }
    public string? Notes { get; set; }
}
