using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectResources;

public record GetProjectResourcesQuery(ulong ProjectId) : IRequest<AppResponse<object>>;
