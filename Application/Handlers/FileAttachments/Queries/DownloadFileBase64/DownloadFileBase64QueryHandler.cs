using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.FileAttachments.Queries.DownloadFileBase64
{
    public class DownloadFileBase64QueryHandler(
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService
) : IRequestHandler<DownloadFileBase64Query, DownloadFileResponse?>
    {
        public async Task<DownloadFileResponse?> Handle(
            DownloadFileBase64Query request, CancellationToken cancellationToken
        )
        {
            var fileAttachment = await fileAttachmentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.FileAttachmentId,
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (fileAttachment == null || fileAttachment.AccessScope == Domain.Enums.FileAccessScope.PROJECT_PRIVATE) return null;

            var base64Content = await fileService.GetFileBase64Async(fileAttachment, cancellationToken);

            return new DownloadFileResponse
            {
                Base64Content = base64Content,
                FileName = fileAttachment.FileName,
                Size = fileAttachment.Size
            };
        }
    }
}
