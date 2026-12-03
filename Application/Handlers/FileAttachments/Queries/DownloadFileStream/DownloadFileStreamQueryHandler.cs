using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.FileAttachments.Queries.DownloadFileStream
{
    public class DownloadFileStreamQueryHandler(
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService
) : IRequestHandler<DownloadFileStreamQuery, DownloadFileResponse?>
    {
        public async Task<DownloadFileResponse?> Handle(
            DownloadFileStreamQuery request, CancellationToken cancellationToken
        )
        {
            var fileAttachment = await fileAttachmentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.FileAttachmentId,
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (fileAttachment == null || fileAttachment.AccessScope == Domain.Enums.FileAccessScope.PROJECT_PRIVATE) return null;

            var stream = await fileService.GetFileStreamAsync(fileAttachment, cancellationToken);

            return new DownloadFileResponse
            {
                Stream = stream,
                FileName = fileAttachment.FileName,
                ContentType = fileAttachment.ContentType,
                Size = fileAttachment.Size
            };
        }
    }
}
