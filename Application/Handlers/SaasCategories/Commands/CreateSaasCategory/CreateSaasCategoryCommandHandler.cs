using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.CreateSaasCategory;

public class CreateSaasCategoryCommandHandler(ISaasCategoryRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasCategoryCommand, AppResponse<SaasCategoryResponse>>
{
    public Task<AppResponse<SaasCategoryResponse>> Handle(CreateSaasCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteWithCodeRetryAsync<SaasCategory, AppResponse<SaasCategoryResponse>>(async ct =>
        {
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "SAAS", repository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse<SaasCategoryResponse>.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            var category = new SaasCategory { Code = code };
            request.ApplyTo(category);
            repository.Add(category);
            await repository.SaveChangesAsync(ct);
            return AppResponse<SaasCategoryResponse>.Success(category.Adapt<SaasCategoryResponse>());
        }, cancellationToken: cancellationToken);
}
