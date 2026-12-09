using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunities;

public class GetCrmOpportunitiesQuery : IRequest<AppResponse<IPaginate<CrmOpportunityListItemResponse>>>
{
    public string? Q { get; set; }
    public CrmPipelineStage? Stage { get; set; }
    public CrmOpportunityType? OpportunityType { get; set; }
    public string? NeedDescription { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? PartnerId { get; set; }
    public ulong? LeadId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
    public string SortBy { get; set; } = "updatedAt";
    public string SortDir { get; set; } = "desc";
}
