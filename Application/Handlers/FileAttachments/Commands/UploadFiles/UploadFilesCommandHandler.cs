using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;

namespace Application.Handlers.FileAttachments.Commands.UploadFiles
{
    public class UploadFilesCommandHandler(
    IFileService fileService,
    IFileAttachmentRepository fileAttachmentRepository
) : IRequestHandler<UploadFilesCommand, List<FileAttachment>>
    {
        public async Task<List<FileAttachment>> Handle(
            UploadFilesCommand request, CancellationToken cancellationToken
        )
        {
            var uploadedFiles = new List<FileAttachment>();

            if (request.Files.Count == 0) return uploadedFiles;

            foreach (var file in request.Files)
            {
                await using var stream = file.OpenReadStream();
                var fileAttachment = await fileService.UploadFileAsync(
                    stream,
                    file.FileName,
                    file.ContentType,
                    request.StorageType,
                    cancellationToken: cancellationToken
                );

                uploadedFiles.Add(fileAttachment);
            }

            if (uploadedFiles.Count <= 0) return uploadedFiles;

            fileAttachmentRepository.AddRange(uploadedFiles);
            await fileAttachmentRepository.SaveChangesAsync(cancellationToken);

            foreach (var file in uploadedFiles)
            {
                file.PublicUrl = fileService.GetFileUrl(file, false);
            }

            return uploadedFiles;
        }
    }
}
