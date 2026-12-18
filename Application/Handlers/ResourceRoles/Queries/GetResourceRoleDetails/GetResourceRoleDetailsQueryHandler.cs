using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoleDetails;

public class GetResourceRoleDetailsQueryHandler(IResourceRoleRepository repository)
    : IRequestHandler<GetResourceRoleDetailsQuery, AppResponse<ResourceRoleResponse>>
{
    public async Task<AppResponse<ResourceRoleResponse>> Handle(
        GetResourceRoleDetailsQuery request, CancellationToken cancellationToken)
    {
        var role = await repository.FirstOrDefaultAsync(
            predicate: r => r.Id == request.Id,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (role == null)
            return AppResponse<ResourceRoleResponse>.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        var counts = await repository.GetActiveProjectCountsAsync(cancellationToken);
        return AppResponse<ResourceRoleResponse>.Success(
            ResourceRoleResponse.From(role, counts.GetValueOrDefault(role.Id)));
    }
}
