using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.CrmAnalytics.Queries.GetCrmStatusBreakdown;

public class GetCrmStatusBreakdownQueryHandler(ICrmQueryService crmQueryService)
    : IRequestHandler<GetCrmStatusBreakdownQuery, AppResponse<CrmStatusBreakdownResponse>>
{
    public async Task<AppResponse<CrmStatusBreakdownResponse>> Handle(
        GetCrmStatusBreakdownQuery request,
        CancellationToken cancellationToken)
    {
        var result = await crmQueryService.GetStatusBreakdownAsync(request, cancellationToken);
        return AppResponse<CrmStatusBreakdownResponse>.Success(result);
    }
}
