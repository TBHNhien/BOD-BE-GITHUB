using Application.Common.Models;
using MediatR;

namespace Application.Handlers.ResourceRoles.Commands.DeleteResourceRole;

public class DeleteResourceRoleCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
