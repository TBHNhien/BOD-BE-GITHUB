using Application.Common.Models;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Roles.Queries.GetRoles;

public class GetRolesQuery : PaginationRequest, IRequest<AppResponse<IPaginate<GetRolesResponse>>>
{
    public string? Search { get; set; }
    public bool? IsActive { get; set; }
}

public class GetRolesResponse
{
    public required ulong Id { get; set; }
    public required string Name { get; set; }
    public required string NameEn { get; set; }
    public required string Code { get; set; }
    public required bool IsActive { get; set; }
    public required DateTime CreatedAt { get; set; }
}
