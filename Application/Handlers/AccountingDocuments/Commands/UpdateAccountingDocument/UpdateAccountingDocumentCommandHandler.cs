using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Commands.UpdateAccountingDocument;

public class UpdateAccountingDocumentCommandHandler(
    IAccountingDocumentRepository documentRepository,
    IAccountingDocumentCategoryRepository categoryRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateAccountingDocumentCommand, AppResponse<AccountingDocumentResponse>>
{
    public async Task<AppResponse<AccountingDocumentResponse>> Handle(
        UpdateAccountingDocumentCommand request, CancellationToken cancellationToken)
    {
        FileAttachment? newUploadedFile = null;
        FileAttachment? oldFileToDelete = null;

        try
        {
            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var document = await documentRepository.GetForUpdateWithFileAsync(request.Id, ct);
                if (document == null)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

                var categoryChanged = document.CategoryId != request.CategoryId;
                var category = await categoryRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.CategoryId,
                    asNoTracking: false,
                    cancellationToken: ct);
                if (category == null)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

                if (categoryChanged && !category.IsActive)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        "Danh mục hồ sơ kế toán đang ngưng sử dụng.", statusCode: HttpStatusCode.BadRequest);

                if (request.File != null)
                {
                    await using var stream = request.File.OpenReadStream();
                    newUploadedFile = await fileService.UploadFileAsync(
                        stream,
                        Path.GetFileName(request.File.FileName),
                        AccountingDocumentFileValidation.GetContentType(request.File.FileName)!,
                        StorageTypeEnum.AccountingPrivate,
                        cancellationToken: ct);
                    newUploadedFile.AccessScope = FileAccessScope.ACCOUNTING_PRIVATE;
                    newUploadedFile.OwnerProjectId = null;

                    fileAttachmentRepository.Add(newUploadedFile);
                    await fileAttachmentRepository.SaveChangesAsync(ct);

                    oldFileToDelete = document.FileAttachment;
                    document.FileAttachmentId = newUploadedFile.Id;
                    document.FileAttachment = newUploadedFile;
                }

                document.CategoryId = category.Id;
                document.Category = category;
                document.Year = request.Year;
                document.Title = request.Title.Trim();
                document.PeriodLabel = string.IsNullOrWhiteSpace(request.PeriodLabel) ? null : request.PeriodLabel.Trim();
                if (request.DocumentDate.HasValue)
                    document.DocumentDate = request.DocumentDate.Value;
                document.Status = request.Status;
                if (request.AllowAiRead.HasValue)
                    document.AllowAiRead = request.AllowAiRead.Value;

                await documentRepository.SaveChangesAsync(ct);

                if (oldFileToDelete != null)
                {
                    fileAttachmentRepository.Remove(oldFileToDelete);
                    await fileAttachmentRepository.SaveChangesAsync(ct);
                }

                return AppResponse<AccountingDocumentResponse>.Success(AccountingDocumentResponse.From(document));
            }, cancellationToken: cancellationToken);

            if (result.Result && oldFileToDelete != null)
            {
                try { await fileService.DeleteFileAsync(oldFileToDelete, CancellationToken.None); }
                catch { /* Keep DB update succeeded even if old physical file cleanup fails */ }
            }

            return result;
        }
        catch
        {
            if (newUploadedFile != null)
                await fileService.DeleteFileAsync(newUploadedFile, CancellationToken.None);
            throw;
        }
    }
}
