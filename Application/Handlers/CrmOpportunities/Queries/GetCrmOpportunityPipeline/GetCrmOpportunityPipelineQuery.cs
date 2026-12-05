using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityPipeline;

public class GetCrmOpportunityPipelineQuery : IRequest<AppResponse<CrmOpportunityPipelineResponse>>
{
    public string? Q { get; set; }
    public CrmOpportunityType? OpportunityType { get; set; }
    public ulong? OwnerUserId { get; set; }
}
