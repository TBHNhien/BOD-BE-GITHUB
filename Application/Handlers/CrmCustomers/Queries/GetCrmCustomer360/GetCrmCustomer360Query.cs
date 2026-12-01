using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using MediatR;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomer360;

public class GetCrmCustomer360Query : IRequest<AppResponse<CrmCustomer360Response>>
{
    public ulong Id { get; set; }
}
