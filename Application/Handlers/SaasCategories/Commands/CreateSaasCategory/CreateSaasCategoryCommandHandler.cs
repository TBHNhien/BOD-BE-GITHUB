using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.CreateSaasCategory;

public class CreateSaasCategoryCommandHandler(ISaasCategoryRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<CreateSaasCategoryCommand, AppResponse<SaasCategoryResponse>>
{
    public async Task<AppResponse<SaasCategoryResponse>> Handle(
        CreateSaasCategoryCommand request, CancellationToken cancellationToken)
    {
        ulong? createdId = null;

        var writeResult = await unitOfWork.ExecuteWithCodeRetryAsync<SaasCategory, AppResponse>(async ct =>
        {
            createdId = null;
            var code = await EntityCodeGenerator.GenerateAsync(request.Name, "SAAS", repository.CodeExistsAsync, ct);
            if (code == null)
                return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);

            var category = new SaasCategory { Code = code };
            request.ApplyTo(category);

            var productLinks = request.BuildMergedProductLinks();
            if (productLinks.Length > 0 && !await repository.SyncProductLinksAsync(category, productLinks, ct))
                return AppResponse.Fail(MessageConstants.Product.NotFound);

            repository.Add(category);
            await repository.SaveChangesAsync(ct);

            createdId = category.Id;
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!writeResult.Result || !createdId.HasValue)
            return AppResponse<SaasCategoryResponse>.Fail(
                writeResult.Message,
                statusCode: (HttpStatusCode)writeResult.StatusCode);

        var created = await repository.GetDetailsForReportingAsync(createdId.Value, cancellationToken);
        return AppResponse<SaasCategoryResponse>.Success(created!);
    }
}
