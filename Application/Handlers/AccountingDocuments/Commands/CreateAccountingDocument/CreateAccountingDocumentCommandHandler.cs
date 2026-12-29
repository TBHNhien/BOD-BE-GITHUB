using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Commands.CreateAccountingDocument;

public class CreateAccountingDocumentCommandHandler(
    IAccountingDocumentRepository documentRepository,
    IAccountingDocumentCategoryRepository categoryRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    IDateTimeService dateTimeService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateAccountingDocumentCommand, AppResponse<AccountingDocumentResponse>>
{
    public async Task<AppResponse<AccountingDocumentResponse>> Handle(
        CreateAccountingDocumentCommand request, CancellationToken cancellationToken)
    {
        // Pre-check outside transaction so we never upload files for invalid requests.
        var existingCategory = await categoryRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.CategoryId,
            asNoTracking: true,
            cancellationToken: cancellationToken);
        if (existingCategory == null)
            return AppResponse<AccountingDocumentResponse>.Fail(
                MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        if (!existingCategory.IsActive)
            return AppResponse<AccountingDocumentResponse>.Fail(
                L.Get("AccountingDocument_CategoryInactive"), statusCode: HttpStatusCode.BadRequest);

        if (request.ParentDocumentId.HasValue)
        {
            var existingParent = await documentRepository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.ParentDocumentId.Value,
                asNoTracking: true,
                cancellationToken: cancellationToken);
            if (existingParent == null)
                return AppResponse<AccountingDocumentResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);
        }

        FileAttachment? uploadedFile = null;
        try
        {
            // Upload file outside the DB transaction to avoid holding locks/connections during I/O.
            await using (var stream = request.File.OpenReadStream())
            {
                uploadedFile = await fileService.UploadFileAsync(
                    stream,
                    Path.GetFileName(request.File.FileName),
                    AccountingDocumentFileValidation.GetContentType(request.File.FileName)!,
                    StorageTypeEnum.AccountingPrivate,
                    cancellationToken: cancellationToken);
            }
            uploadedFile.AccessScope = FileAccessScope.ACCOUNTING_PRIVATE;
            uploadedFile.OwnerProjectId = null;

            var result = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var category = await categoryRepository.FirstOrDefaultAsync(
                    predicate: x => x.Id == request.CategoryId,
                    asNoTracking: false,
                    cancellationToken: ct);
                if (category == null)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

                if (!category.IsActive)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        L.Get("AccountingDocument_CategoryInactive"), statusCode: HttpStatusCode.BadRequest);

                if (request.ParentDocumentId.HasValue &&
                    await documentRepository.GetForUpdateAsync(request.ParentDocumentId.Value, ct) == null)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

                fileAttachmentRepository.Add(uploadedFile);
                await fileAttachmentRepository.SaveChangesAsync(ct);

                var document = new AccountingDocument
                {
                    ParentDocumentId = request.ParentDocumentId,
                    CategoryId = category.Id,
                    Year = request.Year,
                    Title = request.Title.Trim(),
                    PeriodLabel = string.IsNullOrWhiteSpace(request.PeriodLabel) ? null : request.PeriodLabel.Trim(),
                    DocumentDate = request.DocumentDate ?? DateOnly.FromDateTime(dateTimeService.UtcNow),
                    Status = request.Status,
                    AllowAiRead = request.AllowAiRead ?? true,
                    FileAttachmentId = uploadedFile.Id,
                    Category = category,
                    FileAttachment = uploadedFile
                };

                documentRepository.Add(document);
                await documentRepository.SaveChangesAsync(ct);

                return AppResponse<AccountingDocumentResponse>.Success(
                    AccountingDocumentResponse.From(document),
                    statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (!result.Result && uploadedFile != null)
            {
                try { await fileService.DeleteFileAsync(uploadedFile, CancellationToken.None); }
                catch { /* Ignore cleanup failure after unsuccessful DB result */ }
            }

            return result;
        }
        catch
        {
            if (uploadedFile != null)
            {
                try { await fileService.DeleteFileAsync(uploadedFile, CancellationToken.None); }
                catch { /* Preserve original exception if storage cleanup also fails */ }
            }
            throw;
        }
    }
}
