using System.Linq.Expressions;
using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.Services;

public static class ProjectReportingScope
{
    public static Expression<Func<Project, bool>> InPeriod(DateOnly? from, DateOnly? to) => p =>
        ((to == null || (p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) &&
         (from == null || p.ActualEndDate == null || p.ActualEndDate >= from || p.Status == "IN_PROGRESS" || p.Status == "ON_HOLD")) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.ActualEndDate.HasValue && (from == null || phase.ActualEndDate >= from) && (to == null || phase.ActualEndDate <= to) && phase.Finances.Any()) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH &&
            (from == null || f.ReportDate.Year > from.Value.Year || f.ReportDate.Year == from.Value.Year && f.ReportDate.Month >= from.Value.Month) &&
            (to == null || f.ReportDate.Year < to.Value.Year || f.ReportDate.Year == to.Value.Year && f.ReportDate.Month <= to.Value.Month))) ||
        p.Phases.Any(phase => phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.PHASE_RECEIPT &&
            f.ReceiptDate.HasValue && (from == null || f.ReceiptDate >= from) && (to == null || f.ReceiptDate <= to))) ||
        p.CostBreakdowns.Any(f => (from == null || (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) >= from) && (to == null || (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) <= to)) ||
        (p.Contract != null && p.Contract.ValueReports.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to)));
    public static bool Contains(Project p, DateOnly from, DateOnly to) =>
        (((p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) && (p.ActualEndDate == null || p.ActualEndDate >= from || p.Status is "IN_PROGRESS" or "ON_HOLD")) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.ActualEndDate.HasValue && phase.ActualEndDate >= from && phase.ActualEndDate <= to && phase.Finances.Any()) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH &&
            f.ReportDate >= new DateOnly(from.Year, from.Month, 1) && f.ReportDate <= to)) ||
        p.Phases.Any(phase => phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.PHASE_RECEIPT && f.ReceiptDate >= from && f.ReceiptDate <= to)) ||
        p.CostBreakdowns.Any(f => (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) >= from && (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) <= to) ||
        (p.Contract?.ValueReports.Any(f => f.ReportDate >= from && f.ReportDate <= to) ?? false);

    /// <summary>
    /// Shared dashboard segment filter: excludes DRAFT customers and DX customers without a province.
    /// </summary>
    public static Expression<Func<Project, bool>> DashboardSegment(bool? isDigitalTransformation = null) =>
        isDigitalTransformation switch
        {
            true => p => p.CustomerPartner != null
                && p.CustomerPartner.DeletedAt == null
                && p.CustomerPartner.Status.ToUpper() != "DRAFT"
                && p.CustomerPartner.IsDigitalTransformation
                && p.CustomerPartner.ProvinceId != null,
            false => p => p.CustomerPartner == null
                || (p.CustomerPartner.DeletedAt == null
                    && p.CustomerPartner.Status.ToUpper() != "DRAFT"
                    && !p.CustomerPartner.IsDigitalTransformation),
            null => p => p.CustomerPartner == null
                || (p.CustomerPartner.DeletedAt == null
                    && p.CustomerPartner.Status.ToUpper() != "DRAFT"
                    && (!p.CustomerPartner.IsDigitalTransformation || p.CustomerPartner.ProvinceId != null))
        };

    public static bool IsDigitalTransformation(Project p) =>
        p.CustomerPartner != null
        && p.CustomerPartner.DeletedAt == null
        && !string.Equals(p.CustomerPartner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase)
        && p.CustomerPartner.IsDigitalTransformation
        && p.CustomerPartner.ProvinceId.HasValue;

    public static bool IsRegularProject(Project p) =>
        p.CustomerPartner == null
        || (p.CustomerPartner.DeletedAt == null
            && !string.Equals(p.CustomerPartner.Status, "DRAFT", StringComparison.OrdinalIgnoreCase)
            && !p.CustomerPartner.IsDigitalTransformation);
}
