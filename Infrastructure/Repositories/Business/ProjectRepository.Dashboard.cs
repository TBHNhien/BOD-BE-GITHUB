using Application.Common.Helpers;
using System.Linq.Expressions;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public partial class ProjectRepository
{
    public Task<List<ProjectDashboardSourceItem>> GetDashboardProjectsAsync(
        Expression<Func<Project, bool>> predicate,
        CancellationToken cancellationToken)
    {
        return GetDbContext().Projects
            .AsNoTracking()
            .AsSplitQuery()
            .Where(predicate)
            .Select(p => new ProjectDashboardSourceItem
            {
                Id = p.Id,
                Code = p.Code,
                Name = p.Name,
                Status = p.Status,
                ScheduleStatus = p.ScheduleStatus,
                ProgressPercent = p.ProgressPercent,
                StartDate = p.StartDate,
                PlannedEndDate = p.PlannedEndDate,
                PlannedAcceptanceDate = p.PlannedAcceptanceDate,
                ActualEndDate = p.ActualEndDate,
                LastModifiedAt = p.LastModifiedAt,
                CustomerPartnerId = p.CustomerPartnerId,
                CustomerName = p.CustomerPartner != null && p.CustomerPartner.DeletedAt == null
                    ? p.CustomerPartner.Name
                    : null,
                ManagerUserId = p.ManagerUserId,
                ManagerName = p.ManagerUser == null
                    ? null
                    : ((p.ManagerUser.LastName ?? "") + " " + (p.ManagerUser.FirstName ?? "")).Trim() != ""
                        ? ((p.ManagerUser.LastName ?? "") + " " + (p.ManagerUser.FirstName ?? "")).Trim()
                        : p.ManagerUser.UserName ?? p.ManagerUser.Email,
                ContractValue = ProjectContractFunctions.CurrentValue(p.Id),
                ContractCurrency = p.Contract != null ? p.Contract.Currency : null,
                Industries = p.ProjectIndustries
                    .Where(link => link.Industry.DeletedAt == null)
                    .OrderBy(link => link.IndustryId)
                    .Select(link => new ProjectIndustryResponse(
                        link.IndustryId,
                        link.Industry.Code,
                        link.Industry.Name))
                    .ToList(),
                Finances = p.Finances
                    .Select(f => new ProjectDashboardFinanceSnapshot(
                        f.Id,
                        f.ContractRevenue,
                        f.BudgetCost,
                        f.ActualCostCumulative,
                        f.RecognizedRevenueCumulative,
                        f.Currency,
                        f.RecordedAt))
                    .ToList(),
                ProgressHistories = p.ProgressHistories
                    .Select(h => new ProjectDashboardProgressSnapshot(
                        h.Id,
                        h.ProgressPercent,
                        h.RecordedAt))
                    .ToList()
            })
            .ToListAsync(cancellationToken);
    }
}
