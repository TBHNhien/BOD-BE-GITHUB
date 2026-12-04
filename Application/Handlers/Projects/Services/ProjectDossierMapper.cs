using Domain.Entities.System;
namespace Application.Handlers.Projects.Services;

public static class ProjectDossierMapper
{
    public static DTOs.ProjectDocumentFileResponse File(ulong projectId, FileAttachment file) =>
        new(file.Id, file.FileName, file.Size, file.ContentType, $"/api/projects/{projectId}/document-files/{file.Id}/download");
}
