using Application.Common.Constants;
using Application.Handlers.FileAttachments.Queries;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Exceptions;
using MediatR;

namespace Application.Handlers.Projects.Queries.DownloadProjectDocument;

public class DownloadProjectDocumentQueryHandler(IProjectRepository projects, IProjectDossierRepository dossier, IFileService storage)
    : IRequestHandler<DownloadProjectDocumentQuery, DownloadFileResponse>
{
    public async Task<DownloadFileResponse> Handle(DownloadProjectDocumentQuery request, CancellationToken ct)
    {
        if (!await projects.AnyAsync(p => p.Id == request.ProjectId, ct)) throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectNotFound);
        if (!await dossier.IsAttachedFileAsync(request.ProjectId, request.FileId, ct)) throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectFileNotFound);
        var file = await dossier.GetFileAsync(request.ProjectId, request.FileId, ct) ?? throw new ProjectDossierException(404, MessageConstants.ProjectDossier.ProjectFileNotFound);
        var stream = await storage.GetFileStreamAsync(file, ct);
        if (stream == Stream.Null) throw new ProjectDossierException(404, MessageConstants.ProjectDossier.FileContentNotFound);
        return new() { Stream = stream, FileName = file.FileName, ContentType = file.ContentType, Size = file.Size };
    }
}
