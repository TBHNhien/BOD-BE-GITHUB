using System.Linq.Expressions;
using Application.Common.Extensions;
using Domain.Entities.Business;
using Domain.Enums;
namespace Application.Handlers.Projects.Services;

public static class ProjectReportingScope
{
    public static readonly string[] DefaultDigitalTransformationProvinceCodes =
    [
        "15", // Cần Thơ
        "44", // Vĩnh Long
        "24", // Đồng Tháp
        "17", // An Giang
        "19", // Cà Mau
        "40", // Tây Ninh
        "23", // Đồng Nai
        "28", // Khánh Hòa
        "21", // Đắk Lắk
        "25", // Gia Lai
        "30", // Lâm Đồng
        "12"  // Hồ Chí Minh
    ];

    public static Expression<Func<Project, bool>> InPeriod(DateOnly? from, DateOnly? to) => p =>
        ((to == null || (p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) &&
         (from == null || p.ActualEndDate == null || p.ActualEndDate >= from || p.Status == "IN_PROGRESS" || p.Status == "ON_HOLD")) ||
        p.Phases.Any(phase => phase.ActualAcceptanceDate.HasValue && (from == null || phase.ActualAcceptanceDate >= from) && (to == null || phase.ActualAcceptanceDate <= to)) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.ActualEndDate.HasValue && (from == null || phase.ActualEndDate >= from) && (to == null || phase.ActualEndDate <= to) && phase.Finances.Any()) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH &&
            (from == null || f.ReportDate.Year > from.Value.Year || f.ReportDate.Year == from.Value.Year && f.ReportDate.Month >= from.Value.Month) &&
            (to == null || f.ReportDate.Year < to.Value.Year || f.ReportDate.Year == to.Value.Year && f.ReportDate.Month <= to.Value.Month))) ||
        p.Phases.Any(phase => phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.PHASE_RECEIPT &&
            f.ReceiptDate.HasValue && (from == null || f.ReceiptDate >= from) && (to == null || f.ReceiptDate <= to))) ||
        p.Phases.Any(phase => !phase.IsGeneralFinance && phase.Status == ProjectPhaseStatus.ACCEPTED &&
            phase.ActualAcceptanceDate.HasValue && (from == null || phase.ActualAcceptanceDate >= from) && (to == null || phase.ActualAcceptanceDate <= to)) ||
        p.CostBreakdowns.Any(f => (from == null || (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) >= from) && (to == null || (f.ReportDate ?? DateOnly.FromDateTime(f.RecordedAt.AddHours(7))) <= to)) ||
        (p.Contract != null && p.Contract.ValueReports.Any(f => (from == null || f.ReportDate >= from) && (to == null || f.ReportDate <= to)));
    public static bool Contains(Project p, DateOnly from, DateOnly to) =>
        (((p.ActualStartDate ?? p.StartDate) == null || (p.ActualStartDate ?? p.StartDate) <= to) && (p.ActualEndDate == null || p.ActualEndDate >= from || p.Status is "IN_PROGRESS" or "ON_HOLD")) ||
        p.Phases.Any(phase => phase.ActualAcceptanceDate >= from && phase.ActualAcceptanceDate <= to) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.ActualEndDate.HasValue && phase.ActualEndDate >= from && phase.ActualEndDate <= to && phase.Finances.Any()) ||
        p.Phases.Any(phase => !phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.MONTHLY_CASH &&
            f.ReportDate >= new DateOnly(from.Year, from.Month, 1) && f.ReportDate <= to)) ||
        p.Phases.Any(phase => phase.UsesReceiptFinance && phase.Finances.Any(f => f.UpdateOrigin == ProjectFinanceUpdateOrigin.PHASE_RECEIPT && f.ReceiptDate >= from && f.ReceiptDate <= to)) ||
        p.Phases.Any(phase => !phase.IsGeneralFinance && phase.Status == ProjectPhaseStatus.ACCEPTED && phase.ActualAcceptanceDate.HasValue && phase.ActualAcceptanceDate >= from && phase.ActualAcceptanceDate <= to) ||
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

    public static Expression<Func<Project, bool>> ActiveInMonth(DateOnly monthDate)
    {
        var firstDay = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var lastDay = new DateOnly(monthDate.Year, monthDate.Month, DateTime.DaysInMonth(monthDate.Year, monthDate.Month));
        return DashboardSegment(null).AndAlso(p =>
            p.Status != "CANCELLED"
            && p.Status != "PLANNED"
            && (p.ActualStartDate ?? p.StartDate) != null
            && (p.ActualStartDate ?? p.StartDate) <= lastDay
            && (p.ActualEndDate == null || p.ActualEndDate >= firstDay));
    }

    public static bool IsActiveInMonth(Project p, DateOnly monthDate) =>
        (IsRegularProject(p) || IsDigitalTransformation(p))
        && IsActiveStatusAndPeriodInMonth(p.Status, p.ActualStartDate, p.StartDate, p.ActualEndDate, monthDate);

    public static bool IsActiveStatusAndPeriodInMonth(
        string? status,
        DateOnly? actualStartDate,
        DateOnly? startDate,
        DateOnly? actualEndDate,
        DateOnly monthDate)
    {
        if (string.Equals(status, "CANCELLED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "PLANNED", StringComparison.OrdinalIgnoreCase))
            return false;

        var firstDay = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var lastDay = new DateOnly(monthDate.Year, monthDate.Month, DateTime.DaysInMonth(monthDate.Year, monthDate.Month));
        var effectiveStart = actualStartDate ?? startDate;
        return effectiveStart.HasValue
            && effectiveStart.Value <= lastDay
            && (!actualEndDate.HasValue || actualEndDate.Value >= firstDay);
    }

    public static int ActiveDaysInMonth(
        string? status,
        DateOnly? actualStartDate,
        DateOnly? startDate,
        DateOnly? actualEndDate,
        DateOnly monthDate,
        DateOnly? cutoffDate = null)
    {
        if (string.Equals(status, "CANCELLED", StringComparison.OrdinalIgnoreCase)
            || string.Equals(status, "PLANNED", StringComparison.OrdinalIgnoreCase))
            return 0;

        var effectiveStart = actualStartDate ?? startDate;
        if (!effectiveStart.HasValue)
            return 0;

        var firstDay = new DateOnly(monthDate.Year, monthDate.Month, 1);
        var lastDay = new DateOnly(monthDate.Year, monthDate.Month, DateTime.DaysInMonth(monthDate.Year, monthDate.Month));
        if (cutoffDate.HasValue && cutoffDate.Value < lastDay)
            lastDay = cutoffDate.Value;

        if (lastDay < firstDay)
            return 0;

        var overlapStart = effectiveStart.Value > firstDay ? effectiveStart.Value : firstDay;
        var overlapEnd = actualEndDate.HasValue && actualEndDate.Value < lastDay ? actualEndDate.Value : lastDay;

        return overlapStart <= overlapEnd ? (overlapEnd.DayNumber - overlapStart.DayNumber) + 1 : 0;
    }
}
