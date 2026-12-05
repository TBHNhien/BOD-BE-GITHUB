using System.ComponentModel.DataAnnotations;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.FileAttachments.Queries.DownloadFileStream;

public class DownloadFileStreamQuery : IRequest<DownloadFileResponse?>
{
    [Required] public required ulong FileAttachmentId { get; set; }
}
