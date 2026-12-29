using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Aop.Commands.CreateAopDocument;

public sealed class CreateAopDocumentCommandHandler(
    IAopPlanRepository planRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateAopDocumentCommand, AppResponse<AopDocumentDto>>
{
    public async Task<AppResponse<AopDocumentDto>> Handle(
        CreateAopDocumentCommand request, CancellationToken cancellationToken)
    {
        AopConstants.TryParseGroup(request.Group, out var group);

        return await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var isStagedForYear = await planRepository.IsStagedFileForYearAsync(
                AopConstants.DefaultCompanyCode, request.Year, request.FileId, ct);
            if (!isStagedForYear)
                return AppResponse<AopDocumentDto>.Fail(
                    L.Get("Aop_FileNotFoundOrOutOfYearScope", request.FileId, request.Year),
                    statusCode: HttpStatusCode.NotFound);

            var file = await fileAttachmentRepository.FirstOrDefaultAsync(
                predicate: f => f.Id == request.FileId && f.AccessScope == FileAccessScope.AOP_PRIVATE,
                asNoTracking: true,
                cancellationToken: ct);
            if (file == null)
                return AppResponse<AopDocumentDto>.Fail(
                    L.Get("Aop_FileNotFound", request.FileId),
                    statusCode: HttpStatusCode.NotFound);

            if (await planRepository.IsFileAttachedAsync(request.FileId, excludeDocumentId: null, ct))
                return AppResponse<AopDocumentDto>.Fail(
                    L.Get("Aop_FileAlreadyAttached", request.FileId),
                    statusCode: HttpStatusCode.Conflict);

            var plan = await planRepository.GetForUpdateByCompanyAndYearAsync(
                AopConstants.DefaultCompanyCode, request.Year, ct);

            if (plan == null)
            {
                plan = new AopPlan
                {
                    CompanyCode = AopConstants.DefaultCompanyCode,
                    Year = request.Year,
                    Currency = AopConstants.DefaultCurrency,
                    Version = Guid.NewGuid().ToString("N")
                };
                planRepository.Add(plan);
            }

            if (plan.Documents.Count >= AopConstants.MaxFilesPerPlan)
                return AppResponse<AopDocumentDto>.Fail(
                    L.Get("Aop_MaxFilesPerPlanExceeded", AopConstants.MaxFilesPerPlan),
                    statusCode: HttpStatusCode.BadRequest);

            var displayName = string.IsNullOrWhiteSpace(request.DisplayName)
                ? file.FileName
                : request.DisplayName.Trim();

            var document = new AopPlanDocument
            {
                Month = request.Month,
                Group = group,
                DisplayName = displayName,
                FileAttachmentId = file.Id
            };
            plan.Documents.Add(document);

            await planRepository.SaveChangesAsync(ct);

            document.FileAttachment = file;
            return AppResponse<AopDocumentDto>.Success(
                AopReportCalculator.ToDocumentDto(document, request.Year),
                statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
    }
}
