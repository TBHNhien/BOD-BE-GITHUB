using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Commands.UpdateCompanyExpenseCategory;

public class UpdateCompanyExpenseCategoryCommandHandler(ICompanyExpenseCategoryRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateCompanyExpenseCategoryCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateCompanyExpenseCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await repository.GetForUpdateAsync(request.Id, ct);
            if (category == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            request.ApplyTo(category);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);
}
