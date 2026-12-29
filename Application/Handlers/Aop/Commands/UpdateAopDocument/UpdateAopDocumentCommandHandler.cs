using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Aop.Commands.UpdateAopDocument;

public sealed class UpdateAopDocumentCommandHandler(
    IAopPlanRepository planRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateAopDocumentCommand, AppResponse<AopDocumentDto>>
{
    public async Task<AppResponse<AopDocumentDto>> Handle(
        UpdateAopDocumentCommand request, CancellationToken cancellationToken)
    {
        FileAttachment? replacedOldFile = null;

        var response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var document = await planRepository.GetDocumentForUpdateAsync(
                AopConstants.DefaultCompanyCode, request.Year, request.DocumentId, ct);
            if (document == null)
                return AppResponse<AopDocumentDto>.Fail(
                    L.Get("Aop_DocumentNotFound", request.DocumentId),
                    statusCode: HttpStatusCode.NotFound);

            if (request.Month.HasValue)
                document.Month = request.Month.Value;

            if (!string.IsNullOrWhiteSpace(request.Group) && AopConstants.TryParseGroup(request.Group, out var group))
                document.Group = group;

            if (!string.IsNullOrWhiteSpace(request.DisplayName))
                document.DisplayName = request.DisplayName.Trim();

            FileAttachment? newFile = null;
            if (request.FileId.HasValue && request.FileId.Value != document.FileAttachmentId)
            {
                var isStagedForYear = await planRepository.IsStagedFileForYearAsync(
                    AopConstants.DefaultCompanyCode, request.Year, request.FileId.Value, ct);
                if (!isStagedForYear)
                    return AppResponse<AopDocumentDto>.Fail(
                        L.Get("Aop_FileNotFoundOrOutOfYearScope", request.FileId.Value, request.Year),
                        statusCode: HttpStatusCode.NotFound);

                newFile = await fileAttachmentRepository.FirstOrDefaultAsync(
                    predicate: f => f.Id == request.FileId.Value && f.AccessScope == FileAccessScope.AOP_PRIVATE,
                    asNoTracking: true,
                    cancellationToken: ct);
                if (newFile == null)
                    return AppResponse<AopDocumentDto>.Fail(
                        L.Get("Aop_FileNotFound", request.FileId.Value),
                        statusCode: HttpStatusCode.NotFound);

                if (await planRepository.IsFileAttachedAsync(request.FileId.Value, excludeDocumentId: document.Id, ct))
                    return AppResponse<AopDocumentDto>.Fail(
                        L.Get("Aop_FileAlreadyAttached", request.FileId.Value),
                        statusCode: HttpStatusCode.Conflict);

                replacedOldFile = document.FileAttachment;
                document.FileAttachmentId = newFile.Id;
                document.FileAttachment = null!;
            }

            await planRepository.SaveChangesAsync(ct);

            if (replacedOldFile != null)
            {
                fileAttachmentRepository.Remove(replacedOldFile);
                await fileAttachmentRepository.SaveChangesAsync(ct);
            }

            if (newFile != null)
                document.FileAttachment = newFile;

            return AppResponse<AopDocumentDto>.Success(
                AopReportCalculator.ToDocumentDto(document, request.Year));
        }, cancellationToken: cancellationToken);

        if (response.Result && replacedOldFile != null)
        {
            try { await fileService.DeleteFileAsync(replacedOldFile, CancellationToken.None); }
            catch { /* Ignore post-commit storage cleanup error */ }
        }

        return response;
    }
}
