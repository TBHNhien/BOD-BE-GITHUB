using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectStatusCounts;

public class GetProjectStatusCountsQuery : ProjectFilters, IRequest<AppResponse<ProjectStatusCountsResponse>>;
