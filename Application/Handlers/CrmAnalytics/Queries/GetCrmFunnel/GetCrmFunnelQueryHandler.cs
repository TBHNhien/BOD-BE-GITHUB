using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.CrmAnalytics.Queries.GetCrmFunnel;

public class GetCrmFunnelQueryHandler(ICrmQueryService crmQueryService)
    : IRequestHandler<GetCrmFunnelQuery, AppResponse<CrmFunnelResponse>>
{
    public async Task<AppResponse<CrmFunnelResponse>> Handle(
        GetCrmFunnelQuery request,
        CancellationToken cancellationToken)
    {
        var result = await crmQueryService.GetFunnelAsync(request, cancellationToken);
        return AppResponse<CrmFunnelResponse>.Success(result);
    }
}
