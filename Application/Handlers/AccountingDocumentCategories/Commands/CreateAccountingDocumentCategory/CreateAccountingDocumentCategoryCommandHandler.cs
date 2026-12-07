using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.AccountingDocumentCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.AccountingDocumentCategories.Commands.CreateAccountingDocumentCategory;

public class CreateAccountingDocumentCategoryCommandHandler(
    IAccountingDocumentCategoryRepository repository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<CreateAccountingDocumentCategoryCommand, AppResponse<AccountingDocumentCategoryResponse>>
{
    public Task<AppResponse<AccountingDocumentCategoryResponse>> Handle(
        CreateAccountingDocumentCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteWithCodeRetryAsync<AccountingDocumentCategory, AppResponse<AccountingDocumentCategoryResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "ACCDOC", repository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse<AccountingDocumentCategoryResponse>.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            var category = new AccountingDocumentCategory { Code = code };
            request.ApplyTo(category);
            repository.Add(category);
            await repository.SaveChangesAsync(ct);

            return AppResponse<AccountingDocumentCategoryResponse>.Success(
                category.Adapt<AccountingDocumentCategoryResponse>(),
                statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
}
