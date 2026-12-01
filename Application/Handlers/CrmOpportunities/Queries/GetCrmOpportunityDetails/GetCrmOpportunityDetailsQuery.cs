using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;

public class GetCrmOpportunityDetailsQuery : IRequest<AppResponse<CrmOpportunityDetailResponse>>
{
    public ulong Id { get; set; }
}
