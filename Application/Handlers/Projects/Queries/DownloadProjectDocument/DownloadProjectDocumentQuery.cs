using Application.Handlers.FileAttachments.Queries;
using MediatR;

namespace Application.Handlers.Projects.Queries.DownloadProjectDocument;

public class DownloadProjectDocumentQuery : IRequest<DownloadFileResponse>
{
    public ulong ProjectId { get; set; }
    public ulong FileId { get; set; }
}
