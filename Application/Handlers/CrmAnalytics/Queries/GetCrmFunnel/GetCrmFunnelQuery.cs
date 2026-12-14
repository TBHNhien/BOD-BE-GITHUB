using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using MediatR;

namespace Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;

public class GetCrmFunnelQuery : IRequest<AppResponse<CrmFunnelResponse>>
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int? Year { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? IndustryId { get; set; }
}
