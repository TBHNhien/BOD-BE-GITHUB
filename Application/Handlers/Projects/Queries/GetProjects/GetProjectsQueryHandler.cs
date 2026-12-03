using Application.Common.Helpers;
using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjects;

public class GetProjectsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectsQuery, AppResponse<IPaginate<ProjectListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectListItemResponse>>> Handle(
        GetProjectsQuery request, CancellationToken cancellationToken)
    {
        var predicate = request.ToPredicate().AndAlso(p => request.Status == null || p.Status == request.Status);
        if (request.MinContractRevenue != null || request.MaxContractRevenue != null)
        {
            var min = request.MinContractRevenue;
            var max = request.MaxContractRevenue;
            predicate = predicate.AndAlso(p => p.Finances
                .OrderByDescending(finance => finance.RecordedAt).ThenByDescending(finance => finance.Id)
                .Take(1)
                .Any(finance => (min == null || finance.ContractRevenue >= min) &&
                                (max == null || finance.ContractRevenue <= max)));
        }

        var projects = await projectRepository.GetPagingListAsync<ProjectListItemResponse>(
            predicate: predicate,
            orderBy: projects => OrderProjects(projects, request.SortBy, request.SortDir),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        // Vietnam uses UTC+7, including when the API runs on a UTC server.
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        foreach (var project in projects.Items)
            project.DurationMonths = CalculateDurationMonths(project, today);

        return AppResponse<IPaginate<ProjectListItemResponse>>.Success(projects);
    }

    private static decimal? CalculateDurationMonths(ProjectListItemResponse project, DateOnly today)
    {
        if (project.ActualEndDate is null)
        {
            if (project.Status is nameof(ProjectStatus.PLANNED))
                return 0;

            if (project.Status is nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED))
                return null;
        }

        var startDate = project.StartDate;
        var endDate = project.ActualEndDate is { } actualEndDate && actualEndDate < today ? actualEndDate : today;
        if (endDate <= startDate)
            return 0;

        var wholeMonths = (endDate.Year - startDate.Year) * 12 + endDate.Month - startDate.Month;
        if (startDate.AddMonths(wholeMonths) > endDate)
            wholeMonths--;

        var lastAnniversary = startDate.AddMonths(wholeMonths);
        var nextAnniversary = startDate.AddMonths(wholeMonths + 1);
        var partialMonth = (decimal)(endDate.DayNumber - lastAnniversary.DayNumber) /
            (nextAnniversary.DayNumber - lastAnniversary.DayNumber);

        return Math.Round(wholeMonths + partialMonth, 2);
    }

    private static IOrderedQueryable<Project> OrderProjects(
        IQueryable<Project> projects, string sortBy, string sortDir)
    {
        // PostgreSQL sorts NULLs last for ASC and first for DESC by default.
        // Give missing values their own sort key so they stay last in either direction.
        Expression<Func<Project, decimal?>>? metric = sortBy switch
        {
            "contractvalue" => project => ProjectContractFunctions.CurrentValue(project.Id),
            "contractrevenue" => project => project.Finances
                .OrderByDescending(finance => finance.RecordedAt).ThenByDescending(finance => finance.Id)
                .Select(finance => (decimal?)finance.ContractRevenue).FirstOrDefault(),
            "plannedpnl" => project => project.Finances
                .OrderByDescending(finance => finance.RecordedAt).ThenByDescending(finance => finance.Id)
                .Select(finance => (decimal?)(finance.ContractRevenue - finance.BudgetCost)).FirstOrDefault(),
            "budgetusagepercent" => project => project.Finances
                .OrderByDescending(finance => finance.RecordedAt).ThenByDescending(finance => finance.Id)
                .Select(finance => finance.BudgetCost == 0 ? (decimal?)null :
                    finance.ActualCostCumulative / finance.BudgetCost).FirstOrDefault(),
            _ => null
        };
        if (metric != null)
        {
            var missing = Expression.Lambda<Func<Project, bool>>(
                Expression.Equal(metric.Body, Expression.Constant(null, typeof(decimal?))),
                metric.Parameters);
            var orderedByPresence = projects.OrderBy(missing);
            return (sortDir == "asc"
                    ? orderedByPresence.ThenBy(metric)
                    : orderedByPresence.ThenByDescending(metric))
                .ThenBy(project => project.Id);
        }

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
