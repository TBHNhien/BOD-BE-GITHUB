using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectsQuery, AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectListItemResponse>>> Handle(
        GetProjectsQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(request.Q, p => p.Code, p => p.Name);
        var projects = await projectRepository.GetPagingListAsync<ProjectListItemResponse>(
            predicate: search.AndAlso(p =>
                (request.Status == null || p.Status == request.Status) &&
                (request.ScheduleStatus == null || p.ScheduleStatus == request.ScheduleStatus) &&
                (request.ManagerUserId == null || p.ManagerUserId == request.ManagerUserId) &&
                (request.IndustryId == null || p.ProjectIndustries.Any(link => link.IndustryId == request.IndustryId)) &&
                (request.FromDate == null || p.StartDate >= request.FromDate) &&
                (request.ToDate == null || p.StartDate <= request.ToDate)),
            orderBy: projects => OrderProjects(projects, request.SortBy, request.SortDir),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        return AppResponse<IPaginate<ProjectListItemResponse>>.Success(projects);
    }

    private static IOrderedQueryable<Project> OrderProjects(
        IQueryable<Project> projects, string sortBy, string sortDir)
    {
        var ordered = (sortBy, sortDir) switch
        {
            ("code", "asc") => projects.OrderBy(p => p.Code),
            ("code", _) => projects.OrderByDescending(p => p.Code),
            ("name", "asc") => projects.OrderBy(p => p.Name),
            ("name", _) => projects.OrderByDescending(p => p.Name),
            ("progresspercent", "asc") => projects.OrderBy(p => p.ProgressPercent),
            ("progresspercent", _) => projects.OrderByDescending(p => p.ProgressPercent),
            ("startdate", "asc") => projects.OrderBy(p => p.StartDate),
            ("startdate", _) => projects.OrderByDescending(p => p.StartDate),
            ("plannedacceptancedate", "asc") => projects.OrderBy(p => p.PlannedAcceptanceDate),
            ("plannedacceptancedate", _) => projects.OrderByDescending(p => p.PlannedAcceptanceDate),
            (_, "asc") => projects.OrderBy(p => p.LastModifiedAt),
            _ => projects.OrderByDescending(p => p.LastModifiedAt)
        };

        return ordered.ThenBy(p => p.Id);
    }
}
