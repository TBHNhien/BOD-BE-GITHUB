using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeads;

public class GetCrmLeadsQuery : IRequest<AppResponse<IPaginate<CrmLeadListItemResponse>>>
{
    public string? Q { get; set; }
    public CrmLeadPriority? Priority { get; set; }
    public CrmLeadStatus? Status { get; set; }
    public CrmLeadSource? Source { get; set; }
    public string? NeedDescription { get; set; }
    public ulong? IndustryId { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? PartnerId { get; set; }
    /// <summary>Chỉ lấy Lead còn đang theo dõi (NEW, CONTACTED, QUALIFIED); bỏ CONVERTED và DISQUALIFIED.</summary>
    public bool OnlyOpen { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
    public string SortBy { get; set; } = "updatedAt";
    public string SortDir { get; set; } = "desc";
}
