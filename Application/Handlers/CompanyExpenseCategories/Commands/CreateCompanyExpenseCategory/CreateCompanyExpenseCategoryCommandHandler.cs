using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.CompanyExpenseCategories.Commands.CreateCompanyExpenseCategory;

public class CreateCompanyExpenseCategoryCommandHandler(ICompanyExpenseCategoryRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateCompanyExpenseCategoryCommand, AppResponse<CompanyExpenseCategoryResponse>>
{
    public Task<AppResponse<CompanyExpenseCategoryResponse>> Handle(CreateCompanyExpenseCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteWithCodeRetryAsync<CompanyExpenseCategory, AppResponse<CompanyExpenseCategoryResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "EXPENSE", repository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse<CompanyExpenseCategoryResponse>.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            var category = new CompanyExpenseCategory { Code = code };
            request.ApplyTo(category);
            repository.Add(category);
            await repository.SaveChangesAsync(ct);
            return AppResponse<CompanyExpenseCategoryResponse>.Success(category.Adapt<CompanyExpenseCategoryResponse>());
        }, cancellationToken: cancellationToken);
}
