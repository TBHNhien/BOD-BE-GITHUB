using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;

public class UpdateSaasCategoryCommandHandler(ISaasCategoryRepository repository, IUnitOfWork unitOfWork)
    : IRequestHandler<UpdateSaasCategoryCommand, AppResponse<SaasCategoryResponse>>
{
    public Task<AppResponse<SaasCategoryResponse>> Handle(UpdateSaasCategoryCommand request, CancellationToken cancellationToken) =>
        unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var category = await repository.GetForUpdateAsync(request.Id, ct);
            if (category == null)
                return AppResponse<SaasCategoryResponse>.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            request.ApplyTo(category);
            await repository.SaveChangesAsync(ct);
            return AppResponse<SaasCategoryResponse>.Success(category.Adapt<SaasCategoryResponse>());
        }, cancellationToken: cancellationToken);
}
