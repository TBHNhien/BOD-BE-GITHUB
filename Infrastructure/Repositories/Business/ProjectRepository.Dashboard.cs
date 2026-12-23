using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Queries.GetProjects;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;
namespace Infrastructure.Repositories.Business;

public partial class ProjectRepository
{
    public Task<List<Project>> GetDashboardProjectsAsync(Expression<Func<Project, bool>> predicate, CancellationToken ct) =>
        new ProjectDossierRepository(GetDbContext()).QueryAsync(predicate, ct);
    public async Task<IPaginate<ProjectListItemResponse>> GetProjectPageAsync(
        GetProjectsQuery r,
        CancellationToken ct,
        Application.Handlers.Projects.Services.ProjectSuggestedCostContext? suggestedCostContext = null)
    {
        var predicate = r.ToPredicate();
        if (r.HasOpportunity.HasValue)
        {
            var linkedProjectIds = await GetDbContext().CrmOpportunities
                .AsNoTracking()
                .Where(o => o.ProjectId != null)
                .Select(o => o.ProjectId!.Value)
                .Distinct()
                .ToListAsync(ct);

            predicate = r.HasOpportunity.Value
                ? predicate.AndAlso(p => linkedProjectIds.Contains(p.Id))
                : predicate.AndAlso(p => !linkedProjectIds.Contains(p.Id));
        }

        var rows = (await GetDashboardProjectsAsync(predicate, ct)).Where(p => r.Status == null || p.Status == r.Status)
            .Select(p => ProjectListItemResponse.From(p, r.CutoffDate, suggestedCostContext?.ResolveForProject(p, r.CutoffDate))).ToList();
        rows = rows.Where(x => (r.MinContractRevenue == null || x.Contract?.ContractValue >= r.MinContractRevenue) &&
            (r.MaxContractRevenue == null || x.Contract?.ContractValue <= r.MaxContractRevenue)).ToList();
        Func<ProjectListItemResponse, decimal?>? metric = r.SortBy switch
        {
            "contractvalue" or "contractrevenue" => x => x.Contract?.ContractValue,
            "plannedpnl" => x => x.LatestFinance?.PlannedPnL,
            "budgetusagepercent" => x => x.LatestFinance?.BudgetUsagePercent,
            "progresspercent" => x => x.ProgressPercent,
            _ => null
        };
        IEnumerable<ProjectListItemResponse> ordered;
        if (metric != null) ordered = r.SortDir == "asc" ? rows.OrderBy(x => !metric(x).HasValue).ThenBy(metric).ThenBy(x => x.Id)
            : rows.OrderBy(x => !metric(x).HasValue).ThenByDescending(metric).ThenBy(x => x.Id);
        else
        {
            Func<ProjectListItemResponse, object?> key = r.SortBy switch
            {
                "code" => x => x.Code,
                "name" => x => x.Name,
                "startdate" => x => x.StartDate,
                "plannedacceptancedate" => x => x.PlannedAcceptanceDate,
                _ => x => x.UpdatedAt
            };
            ordered = r.SortDir == "asc" ? rows.OrderBy(key).ThenBy(x => x.Id) : rows.OrderByDescending(key).ThenBy(x => x.Id);
        }
        return new Paginate<ProjectListItemResponse>(ordered, r.Page, r.PageSize, 1);
    }
}
