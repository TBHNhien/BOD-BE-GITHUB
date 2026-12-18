using Application.Common.Models;
using Application.Handlers.ResourceRoles.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.ResourceRoles.Queries.GetResourceRoles;

public class GetResourceRolesQueryHandler(IResourceRoleRepository repository)
    : IRequestHandler<GetResourceRolesQuery, AppResponse<List<ResourceRoleResponse>>>
{
    public async Task<AppResponse<List<ResourceRoleResponse>>> Handle(
        GetResourceRolesQuery request, CancellationToken cancellationToken)
    {
        var keyword = request.Q?.Trim();
        var roles = await repository.GetAllAsync(
            predicate: r =>
                (!request.IsActive.HasValue || r.IsActive == request.IsActive.Value) &&
                (string.IsNullOrEmpty(keyword) ||
                 r.Name.ToLower().Contains(keyword.ToLower()) ||
                 r.Code.ToLower().Contains(keyword.ToLower())),
            orderBy: q => q.OrderBy(r => r.SortOrder).ThenBy(r => r.Name).ThenBy(r => r.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var counts = await repository.GetActiveProjectCountsAsync(cancellationToken);
        var items = roles
            .Select(r => ResourceRoleResponse.From(r, counts.GetValueOrDefault(r.Id)))
            .ToList();

        return AppResponse<List<ResourceRoleResponse>>.Success(items);
    }
}
