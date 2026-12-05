using Application.Common.Models;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;

public class DeleteCrmOpportunityCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
