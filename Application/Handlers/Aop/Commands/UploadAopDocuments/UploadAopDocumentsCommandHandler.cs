using System.Net;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Aop.Commands.UploadAopDocuments;

public sealed class UploadAopDocumentsCommandHandler(
    IAopPlanRepository planRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    ICurrentUserService currentUser,
    IDateTimeService clock,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UploadAopDocumentsCommand, AppResponse<AopDocumentUploadResponse>>
{
    public async Task<AppResponse<AopDocumentUploadResponse>> Handle(
        UploadAopDocumentsCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not { } actor)
            return AppResponse<AopDocumentUploadResponse>.Fail(
                L.Get("Aop_CurrentUserUnknown"),
                statusCode: HttpStatusCode.Unauthorized);

        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        foreach (var file in request.Files)
        {
            await using var source = file.OpenReadStream();
            var contentHash = await SHA256.HashDataAsync(source, cancellationToken);
            hash.AppendData(Encoding.UTF8.GetBytes(JsonSerializer.Serialize(new { file.FileName, file.Length, file.ContentType })));
            hash.AppendData(contentHash);
        }
        var payloadHash = Convert.ToHexString(hash.GetHashAndReset());

        var existingBatch = await planRepository.GetUploadBatchAsync(
            AopConstants.DefaultCompanyCode, request.Year, request.Month, request.OperationId, cancellationToken);
        if (existingBatch != null)
            return await BuildReplayResponseAsync(existingBatch, actor, payloadHash, request.Year, request.Month, cancellationToken);

        var uploaded = new List<FileAttachment>();
        try
        {
            foreach (var file in request.Files)
            {
                var safeName = Path.GetFileName(file.FileName);
                var contentType = AopFileValidation.GetContentType(safeName)!;
                await using var stream = file.OpenReadStream();
                var uploadedFile = await fileService.UploadFileAsync(
                    stream, safeName, contentType, StorageTypeEnum.AopPrivate, cancellationToken: cancellationToken);
                uploadedFile.AccessScope = FileAccessScope.AOP_PRIVATE;
                uploaded.Add(uploadedFile);
            }

            var reusedExistingBatch = false;
            var response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
            {
                var batch = await planRepository.GetUploadBatchAsync(
                    AopConstants.DefaultCompanyCode, request.Year, request.Month, request.OperationId, ct);
                if (batch != null)
                {
                    reusedExistingBatch = true;
                    return await BuildReplayResponseAsync(batch, actor, payloadHash, request.Year, request.Month, ct);
                }

                fileAttachmentRepository.AddRange(uploaded);
                await fileAttachmentRepository.SaveChangesAsync(ct);

                planRepository.AddUploadBatch(new AopDocumentUploadBatch
                {
                    CompanyCode = AopConstants.DefaultCompanyCode,
                    Year = request.Year,
                    Month = request.Month,
                    OperationId = request.OperationId,
                    PayloadHash = payloadHash,
                    FileIds = uploaded.Select(f => checked((long)f.Id)).ToArray(),
                    CreatedByUserId = actor,
                    RecordedAt = clock.UtcNow
                });
                await planRepository.SaveChangesAsync(ct);

                var dtos = uploaded.Select(f => ToStagedFileDto(request.Year, f)).ToList();
                return AppResponse<AopDocumentUploadResponse>.Success(
                    new AopDocumentUploadResponse(request.Year, request.Month, dtos),
                    statusCode: HttpStatusCode.Created);
            }, cancellationToken: cancellationToken);

            if (reusedExistingBatch || !response.Result)
                await CleanupFilesAsync(uploaded);

            return response;
        }
        catch
        {
            await CleanupFilesAsync(uploaded);
            throw;
        }
    }

    private async Task<AppResponse<AopDocumentUploadResponse>> BuildReplayResponseAsync(
        AopDocumentUploadBatch batch, ulong actor, string payloadHash, int year, int month, CancellationToken ct)
    {
        if (batch.CreatedByUserId != actor)
            return AppResponse<AopDocumentUploadResponse>.Fail(
                L.Get("Aop_OperationIdUsedByOtherUser"),
                statusCode: HttpStatusCode.Forbidden);

        if (!string.Equals(batch.PayloadHash, payloadHash, StringComparison.Ordinal))
            return AppResponse<AopDocumentUploadResponse>.Fail(
                L.Get("Aop_OperationIdDifferentFiles"),
                statusCode: HttpStatusCode.Conflict);

        var ids = batch.FileIds.Select(x => checked((ulong)x)).ToArray();
        var existing = await fileAttachmentRepository.GetAllAsync(
            predicate: f => ids.Contains(f.Id) && f.AccessScope == FileAccessScope.AOP_PRIVATE,
            asNoTracking: true,
            cancellationToken: ct);

        return AppResponse<AopDocumentUploadResponse>.Success(
            new AopDocumentUploadResponse(year, month, existing.Select(f => ToStagedFileDto(year, f)).ToList()));
    }

    private static AopStagedFileDto ToStagedFileDto(int year, FileAttachment file) =>
        new(
            file.Id,
            file.FileName,
            file.ContentType ?? "application/octet-stream",
            file.Size,
            AopFileValidation.CanPreview(file.ContentType),
            AopConstants.BuildDownloadUrl(year, file.Id));

    private async Task CleanupFilesAsync(IEnumerable<FileAttachment> files)
    {
        foreach (var file in files)
        {
            try { await fileService.DeleteFileAsync(file, CancellationToken.None); }
            catch { /* Preserve original outcome */ }
        }
    }
}
