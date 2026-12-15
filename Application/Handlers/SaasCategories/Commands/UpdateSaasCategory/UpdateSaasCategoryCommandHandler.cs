using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;

public class UpdateSaasCategoryCommandHandler(
    ISaasCategoryRepository repository,
    IProductRepository productRepository,
    IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasCategoryCommand, AppResponse<SaasCategoryResponse>>
{
    public async Task<AppResponse<SaasCategoryResponse>> Handle(
        UpdateSaasCategoryCommand request, CancellationToken cancellationToken)
    {
        var writeResult = await unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await repository.GetForUpdateAsync(request.Id, ct);
            if (category == null)
                return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            if (request.ProductId != category.ProductId)
            {
                if (await repository.HasSubscriptionsAsync(category.Id, ct))
                    return AppResponse.Fail(
                        "Cannot change productId of a SaaS package that already has subscriptions.",
                        statusCode: HttpStatusCode.Conflict);

                if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, ct))
                    return AppResponse.Fail(MessageConstants.Product.NotFound);
            }

            if (request.Code != null && !string.Equals(request.Code, category.Code, StringComparison.Ordinal))
            {
                if (await repository.CodeExistsAsync(request.Code, ct))
                    return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict);
            }

            request.ApplyTo(category);
            await repository.SaveChangesAsync(ct);
            return AppResponse.Success();
        }, cancellationToken: cancellationToken);

        if (!writeResult.Result)
            return AppResponse<SaasCategoryResponse>.Fail(
                writeResult.Message,
                statusCode: (HttpStatusCode)writeResult.StatusCode);

        var updated = await repository.GetDetailsForReportingAsync(request.Id, cancellationToken);
        return AppResponse<SaasCategoryResponse>.Success(updated!);
    }
}
