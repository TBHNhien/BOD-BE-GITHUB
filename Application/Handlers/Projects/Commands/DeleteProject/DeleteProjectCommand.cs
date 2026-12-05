using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Projects.Commands.DeleteProject;

public class DeleteProjectCommand : IRequest<AppResponse>
{
    public long ExpectedProjectRevision { get; set; }
    public ulong Id { get; set; }
}
