using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

namespace Application.Handlers.FileAttachments.Commands.UploadBase64Files
{
    public partial class UploadBase64FilesCommandHandler(
    IFileService fileService,
    IFileAttachmentRepository fileAttachmentRepository
) : IRequestHandler<UploadBase64FilesCommand, List<FileAttachment>>
    {
        public async Task<List<FileAttachment>> Handle(
            UploadBase64FilesCommand request, CancellationToken cancellationToken
        )
        {
            var uploadedFiles = new List<FileAttachment>();

            if (request.Files.Count == 0) return uploadedFiles;

            foreach (var fileDef in request.Files)
            {
                if (string.IsNullOrWhiteSpace(fileDef.Base64String)) continue;

                var base64Data = fileDef.Base64String;
                var contentType = "application/octet-stream";

                var match = Base64Regex().Match(base64Data);
                if (match.Success)
                {
                    contentType = match.Groups["type"].Value;
                    base64Data = match.Groups["data"].Value;
                }

                try
                {
                    var fileBytes = Convert.FromBase64String(base64Data);
                    using var stream = new MemoryStream(fileBytes);

                    var fileAttachment = await fileService.UploadFileAsync(
                        stream,
                        fileDef.FileName,
                        contentType,
                        request.StorageType,
                        cancellationToken: cancellationToken
                    );

                    uploadedFiles.Add(fileAttachment);
                }
                catch (FormatException)
                {
                }
            }

            if (uploadedFiles.Count <= 0) return uploadedFiles;

            fileAttachmentRepository.AddRange(uploadedFiles);
            await fileAttachmentRepository.SaveChangesAsync(cancellationToken);

            return uploadedFiles;
        }

        [GeneratedRegex(@"^data:(?<type>.+?);base64,(?<data>.+)")]
        private static partial Regex Base64Regex();
    }
}
