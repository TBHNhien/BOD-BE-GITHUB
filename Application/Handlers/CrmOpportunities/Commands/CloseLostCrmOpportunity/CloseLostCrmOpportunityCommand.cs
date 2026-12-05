using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.CloseLostCrmOpportunity;

public class CloseLostCrmOpportunityCommand : IRequest<AppResponse>
{
    [JsonIgnore] public ulong Id { get; set; }
    public string LostReason { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public DateOnly? ClosedAt { get; set; }
}
