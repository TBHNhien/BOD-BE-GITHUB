using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveCustomerSegments;

public class GetExecutiveCustomerSegmentsQueryHandler(IExecutiveDashboardService dashboardService)
    : IRequestHandler<GetExecutiveCustomerSegmentsQuery, AppResponse<ExecutiveCustomerSegmentsResponse>>
{
    public async Task<AppResponse<ExecutiveCustomerSegmentsResponse>> Handle(
        GetExecutiveCustomerSegmentsQuery request,
        CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetCustomerSegmentsAsync(request, cancellationToken);
        return AppResponse<ExecutiveCustomerSegmentsResponse>.Success(result);
    }
}
