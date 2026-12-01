using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmCustomers.Commands.CreateCrmCrossSell;

public class CreateCrmCrossSellCommand : IRequest<AppResponse<CrmOpportunityCreatedResponse>>
{
    [JsonIgnore] public ulong CustomerId { get; set; }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.CROSS_SELL;
    public decimal ExpectedValue { get; set; }
    public int? Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
