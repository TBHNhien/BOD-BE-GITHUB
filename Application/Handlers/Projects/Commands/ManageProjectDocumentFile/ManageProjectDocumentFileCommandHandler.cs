using System.Net;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;

namespace Application.Handlers.Projects.Commands.ManageProjectDocumentFile;

public class ManageProjectDocumentFileCommandHandler(ProjectDossierService service)
    : IRequestHandler<ManageProjectDocumentFileCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(ManageProjectDocumentFileCommand request, CancellationToken cancellationToken)
    {
        var result = await service.ManageFileAsync(request, cancellationToken);
        return AppResponse<ProjectDossierMutationResponse>.Success(result,
            statusCode: HttpStatusCode.OK);
    }
}
