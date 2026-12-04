using Application.Common.Models;
using Application.Handlers.Dashboard.DTOs;
using MediatR;

namespace Application.Handlers.Dashboard.Queries.GetExecutiveCustomerSegments;

public class GetExecutiveCustomerSegmentsQuery
    : ExecutiveDashboardFilterRequest, IRequest<AppResponse<ExecutiveCustomerSegmentsResponse>>
{
}
