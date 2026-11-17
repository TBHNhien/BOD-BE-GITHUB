using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.FileAttachments.Commands.GenerateImageThumbnails;

public class GenerateImageThumbnailsCommand : IRequest<AppResponse>
{
    public int ThumbnailWidth { get; set; } = 480;
    public int ThumbnailQuality { get; set; } = 75;
    public bool GenerateAll { get; set; } = false;
    public List<ulong> FileAttachmentIds { get; set; } = [];
}