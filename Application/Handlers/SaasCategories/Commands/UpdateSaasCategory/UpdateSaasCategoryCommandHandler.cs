using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;

public class UpdateSaasCategoryCommandHandler(ISaasCategoryRepository repository, IUnitOfWork unitOfWork)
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

            request.ApplyTo(category);

            if (request.HasProductLinksUpdate)
            {
                var productLinks = request.BuildMergedProductLinks();
                if (!await repository.SyncProductLinksAsync(category, productLinks, ct))
                    return AppResponse.Fail(MessageConstants.Product.NotFound);
            }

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
