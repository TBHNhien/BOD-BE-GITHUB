using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.FileAttachments.Queries.GetFileUrl
{
    public class GetFileUrlQueryHandler(
        IFileAttachmentRepository fileAttachmentRepository,
        IFileService fileService
    ) : IRequestHandler<GetFileUrlQuery, GetFileUrlResponse?>
    {
        public async Task<GetFileUrlResponse?> Handle(GetFileUrlQuery request, CancellationToken cancellationToken)
        {
            var fileAttachment = await fileAttachmentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.FileAttachmentId,
                asNoTracking: true,
                cancellationToken: cancellationToken
            );

            if (fileAttachment == null || fileAttachment.AccessScope == Domain.Enums.FileAccessScope.PROJECT_PRIVATE) return null;

            var filePath = fileService.GetFileUrl(fileAttachment, false);
            var thumbnailPath = fileService.GetFileUrl(fileAttachment);

            return new GetFileUrlResponse
            {
                FilePath = filePath,
                ThumbnailPath = thumbnailPath
            };
        }
    }
}
