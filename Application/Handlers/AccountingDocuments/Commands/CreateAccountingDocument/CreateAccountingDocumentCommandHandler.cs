using System.Net;
using Application.Common.Constants;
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
        FileAttachment? uploadedFile = null;
        try
        {
            return await unitOfWork.ExecuteInTransactionAsync(async ct =>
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
                        "Danh mục hồ sơ kế toán đang ngưng sử dụng.", statusCode: HttpStatusCode.BadRequest);

                if (request.ParentDocumentId.HasValue &&
                    await documentRepository.GetForUpdateAsync(request.ParentDocumentId.Value, ct) == null)
                    return AppResponse<AccountingDocumentResponse>.Fail(
                        MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

                await using var stream = request.File.OpenReadStream();
                uploadedFile = await fileService.UploadFileAsync(
                    stream,
                    Path.GetFileName(request.File.FileName),
                    AccountingDocumentFileValidation.GetContentType(request.File.FileName)!,
                    StorageTypeEnum.AccountingPrivate,
                    cancellationToken: ct);
                uploadedFile.AccessScope = FileAccessScope.ACCOUNTING_PRIVATE;
                uploadedFile.OwnerProjectId = null;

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
        }
        catch
        {
            if (uploadedFile != null)
                await fileService.DeleteFileAsync(uploadedFile, CancellationToken.None);
            throw;
        }
    }
}
