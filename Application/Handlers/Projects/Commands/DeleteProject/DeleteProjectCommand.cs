using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Projects.Commands.DeleteProject;

public class DeleteProjectCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
