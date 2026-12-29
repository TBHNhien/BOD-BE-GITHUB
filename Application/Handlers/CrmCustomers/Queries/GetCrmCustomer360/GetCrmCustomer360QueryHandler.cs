using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomer360;

public class GetCrmCustomer360QueryHandler(ICrmQueryService crmQueryService)
    : IRequestHandler<GetCrmCustomer360Query, AppResponse<CrmCustomer360Response>>
{
    public async Task<AppResponse<CrmCustomer360Response>> Handle(
        GetCrmCustomer360Query request,
        CancellationToken cancellationToken)
    {
        var result = await crmQueryService.GetCustomer360Async(request.Id, cancellationToken);
        if (result == null)
            return AppResponse<CrmCustomer360Response>.Fail(L.Get("Crm_CustomerOrPartnerNotFound"), statusCode: HttpStatusCode.NotFound);

        return AppResponse<CrmCustomer360Response>.Success(result);
    }
}
