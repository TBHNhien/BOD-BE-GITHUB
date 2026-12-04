using System.Linq.Expressions;
using Domain.Entities.Business;
namespace Application.Handlers.Projects.Services;

public static class ProjectReportingScope
{
    public static Expression<Func<Project, bool>> InPeriod(DateOnly? from, DateOnly? to) => p =>
        ((to == null || (p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) &&
         (from == null || p.ActualEndDate == null || p.ActualEndDate >= from || p.Status == "IN_PROGRESS" || p.Status == "ON_HOLD")) ||
        p.Phases.Any(phase => phase.Finances.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to))) ||
        p.ARReports.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to)) ||
        p.CostBreakdowns.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to)) ||
        (p.Contract != null && p.Contract.ValueReports.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to)));
    public static bool Contains(Project p, DateOnly from, DateOnly to) =>
        (((p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) && (p.ActualEndDate == null || p.ActualEndDate >= from || p.Status is "IN_PROGRESS" or "ON_HOLD")) ||
        p.Phases.Any(phase => phase.Finances.Any(f => f.ReportDate >= from && f.ReportDate <= to)) ||
        p.ARReports.Any(f => f.ReportDate >= from && f.ReportDate <= to) ||
        p.CostBreakdowns.Any(f => f.ReportDate >= from && f.ReportDate <= to) ||
        (p.Contract?.ValueReports.Any(f => f.ReportDate >= from && f.ReportDate <= to) ?? false);
}
