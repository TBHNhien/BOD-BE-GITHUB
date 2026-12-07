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
            var document = await repository.FirstOrDefaultAsync(
                predicate: x => x.Id == request.Id,
                asNoTracking: false,
                cancellationToken: ct);
            if (document == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            repository.Remove(document);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
