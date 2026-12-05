using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectProducts;

public class GetProjectProductsQuery : IRequest<AppResponse<List<ProjectProductResponse>>>
{
    public ulong Id { get; set; }
}
