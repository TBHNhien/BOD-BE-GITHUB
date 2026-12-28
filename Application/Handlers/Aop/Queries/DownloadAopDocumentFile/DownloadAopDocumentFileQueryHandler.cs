using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Aop.Queries.DownloadAopDocumentFile;

public sealed class DownloadAopDocumentFileQueryHandler(
    IAopPlanRepository planRepository,
    IFileService fileService)
    : IRequestHandler<DownloadAopDocumentFileQuery, AopDocumentDownloadResult?>
{
    public async Task<AopDocumentDownloadResult?> Handle(
        DownloadAopDocumentFileQuery request, CancellationToken cancellationToken)
    {
        var file = await planRepository.GetFileAttachmentForYearAsync(
            AopConstants.DefaultCompanyCode, request.Year, request.FileId, cancellationToken);
        if (file == null)
            return null;

        var stream = await fileService.GetFileStreamAsync(file, cancellationToken);
        if (stream == Stream.Null)
            return null;

        var contentType = string.IsNullOrWhiteSpace(file.ContentType)
            ? AopFileValidation.GetContentType(file.FileName) ?? "application/octet-stream"
            : file.ContentType;

        return new AopDocumentDownloadResult(
            stream,
            contentType,
            file.FileName,
            AopFileValidation.CanPreview(contentType));
    }
}
