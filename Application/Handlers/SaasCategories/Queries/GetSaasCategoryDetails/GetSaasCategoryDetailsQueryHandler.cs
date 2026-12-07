using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasCategories.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.SaasCategories.Queries.GetSaasCategoryDetails;

public class GetSaasCategoryDetailsQueryHandler(ISaasCategoryRepository repository)
    : IRequestHandler<GetSaasCategoryDetailsQuery, AppResponse<SaasCategoryResponse>>
{
    public async Task<AppResponse<SaasCategoryResponse>> Handle(
        GetSaasCategoryDetailsQuery request, CancellationToken cancellationToken)
    {
        var category = await repository.FirstOrDefaultAsync<SaasCategoryResponse>(
            predicate: x => x.Id == request.Id, asNoTracking: true, cancellationToken: cancellationToken);
        return category == null
            ? AppResponse<SaasCategoryResponse>.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound)
            : AppResponse<SaasCategoryResponse>.Success(category);
    }
}
