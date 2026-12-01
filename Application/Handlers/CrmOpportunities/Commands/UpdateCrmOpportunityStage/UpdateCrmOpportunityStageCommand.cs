using System.Text.Json.Serialization;
using Application.Common.Models;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;

public class UpdateCrmOpportunityStageCommand : IRequest<AppResponse>
{
    [JsonIgnore] public ulong Id { get; set; }
    public CrmPipelineStage Stage { get; set; }
    public int? Probability { get; set; }
    public decimal? ExpectedValue { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
