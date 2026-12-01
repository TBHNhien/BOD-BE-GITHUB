using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using MediatR;

namespace Application.Handlers.CrmLeads.Queries.GetCrmLeadDetails;

public class GetCrmLeadDetailsQuery : IRequest<AppResponse<CrmLeadDetailResponse>>
{
    public ulong Id { get; set; }
}
