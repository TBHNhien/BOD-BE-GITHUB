using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.DeleteCrmLead;

public class DeleteCrmLeadCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
