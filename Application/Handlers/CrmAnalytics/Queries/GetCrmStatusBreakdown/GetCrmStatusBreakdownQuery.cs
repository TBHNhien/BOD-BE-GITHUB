using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using MediatR;

namespace Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;

public class GetCrmStatusBreakdownQuery : IRequest<AppResponse<CrmStatusBreakdownResponse>>
{
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public ulong? OwnerUserId { get; set; }
    public ulong? IndustryId { get; set; }
}
