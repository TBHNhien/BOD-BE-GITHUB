using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.FileAttachments.Commands.GenerateImageThumbnails
{
    public class GenerateImageThumbnailsCommandHandler(
        IFileAttachmentRepository fileAttachmentRepository,
        IFileService fileService
    ) : IRequestHandler<GenerateImageThumbnailsCommand, AppResponse>
    {
        public async Task<AppResponse> Handle(GenerateImageThumbnailsCommand request, CancellationToken cancellationToken)
        {
            var fileAttachments = await fileAttachmentRepository.GetAllAsync(
                predicate: x => x.AccessScope != Domain.Enums.FileAccessScope.PROJECT_PRIVATE && (request.GenerateAll ||
                     request.FileAttachmentIds.Contains(x.Id) ||
                     string.IsNullOrWhiteSpace(x.ThumbnailPath)),
                cancellationToken: cancellationToken
            );

            await fileService.GenerateThumbnailAsync(
                fileAttachments,
                request.ThumbnailWidth,
                request.ThumbnailQuality,
                cancellationToken
            );

            await fileAttachmentRepository.SaveChangesAsync(cancellationToken);

            return AppResponse.Success(MessageConstants.FileAttachment.ProcessedFiles(fileAttachments.Count));
        }
    }
}
