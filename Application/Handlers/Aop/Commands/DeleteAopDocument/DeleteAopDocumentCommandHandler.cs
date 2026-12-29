using System.Net;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;

namespace Application.Handlers.Aop.Commands.DeleteAopDocument;

public sealed class DeleteAopDocumentCommandHandler(
    IAopPlanRepository planRepository,
    IFileAttachmentRepository fileAttachmentRepository,
    IFileService fileService,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteAopDocumentCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        DeleteAopDocumentCommand request, CancellationToken cancellationToken)
    {
        FileAttachment? removedFile = null;

        var response = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var document = await planRepository.GetDocumentForUpdateAsync(
                AopConstants.DefaultCompanyCode, request.Year, request.DocumentId, ct);
            if (document == null)
                return AppResponse.Fail(
                    L.Get("Aop_DocumentNotFound", request.DocumentId),
                    statusCode: HttpStatusCode.NotFound);

            removedFile = document.FileAttachment;
            planRepository.RemoveDocument(document);
            await planRepository.SaveChangesAsync(ct);

            if (removedFile != null)
            {
                fileAttachmentRepository.Remove(removedFile);
                await fileAttachmentRepository.SaveChangesAsync(ct);
            }

            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (response.Result && removedFile != null)
        {
            try { await fileService.DeleteFileAsync(removedFile, CancellationToken.None); }
            catch { /* Ignore post-commit storage cleanup error */ }
        }

        return response;
    }
}
