using System.ComponentModel.DataAnnotations;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.FileAttachments.Queries.DownloadFileBase64;

public class DownloadFileBase64Query : IRequest<DownloadFileResponse?>
{
    [Required] public required ulong FileAttachmentId { get; set; }
}
