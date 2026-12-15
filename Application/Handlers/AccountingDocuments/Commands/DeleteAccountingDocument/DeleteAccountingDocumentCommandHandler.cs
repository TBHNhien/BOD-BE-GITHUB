using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.AccountingDocuments.Commands.DeleteAccountingDocument;

public class DeleteAccountingDocumentCommandHandler(
    IAccountingDocumentRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteAccountingDocumentCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteAccountingDocumentCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var document = await repository.GetForUpdateAsync(request.Id, ct);
            if (document == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            if (await repository.HasChildrenAsync(document.Id, ct))
                return AppResponse.Fail(MessageConstants.AccountingDocument.HasChildren,
                    statusCode: HttpStatusCode.Conflict);

            repository.Remove(document);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
