using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectProducts;

public class GetProjectProductsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectProductsQuery, AppResponse<List<ProjectProductResponse>>>
{
    public async Task<AppResponse<List<ProjectProductResponse>>> Handle(
        GetProjectProductsQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<List<ProjectProductResponse>>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var products = await projectRepository.GetProjectProductsAsync(request.Id, cancellationToken);
        return AppResponse<List<ProjectProductResponse>>.Success(products);
    }
}
