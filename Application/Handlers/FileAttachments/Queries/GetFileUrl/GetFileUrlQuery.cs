using System.ComponentModel.DataAnnotations;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.FileAttachments.Queries.GetFileUrl;

public class GetFileUrlQuery : IRequest<GetFileUrlResponse?>
{
    [Required] public required ulong FileAttachmentId { get; set; }
}

public class GetFileUrlResponse
{
    public string FilePath { get; set; } = string.Empty;
    public string ThumbnailPath { get; set; } = string.Empty;
}