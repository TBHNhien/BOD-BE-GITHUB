using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Roles.Commands.DeleteRole;

public record DeleteRoleCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
