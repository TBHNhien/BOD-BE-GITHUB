using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.DeleteAccountingDocumentCategory;

public class DeleteAccountingDocumentCategoryCommandHandler(
    IAccountingDocumentCategoryRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<DeleteAccountingDocumentCategoryCommand, AppResponse>
{
    public Task<AppResponse> Handle(DeleteAccountingDocumentCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await repository.GetForUpdateAsync(request.Id, ct);
            if (category == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            repository.Remove(category);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
