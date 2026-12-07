using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.UpdateAccountingDocumentCategory;

public class UpdateAccountingDocumentCategoryCommandHandler(
    IAccountingDocumentCategoryRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateAccountingDocumentCategoryCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateAccountingDocumentCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await repository.GetForUpdateAsync(request.Id, ct);
            if (category == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            request.ApplyTo(category);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
