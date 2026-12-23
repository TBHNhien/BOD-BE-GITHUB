using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Handlers.Projects.Services;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectFilters
{
    public int? Year { get; set; }
    public DateOnly? AsOfDate { get; set; }
    public ulong? SalesUserId { get; set; }
    public string? Currency { get; set; }
    public DateOnly CutoffDate
    {
        get
        {
            var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
            var end = AsOfDate ?? ToDate ?? (Year.HasValue ? new DateOnly(Year.Value, 12, 31) : today);
            return end > today ? today : end;
        }
    }
    public string? Q { get; set => field = value?.Trim(); }
    public string? ScheduleStatus { get; set => field = value?.Trim(); }
    public ulong? ManagerUserId { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public bool? IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public ulong? IndustryId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public decimal? MinContractValue { get; set; }
    public decimal? MaxContractValue { get; set; }

    public Expression<Func<Project, bool>> ToPredicate()
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(Q, p => p.Code, p => p.Name);
        var from = FromDate ?? (Year.HasValue ? new DateOnly(Year.Value, 1, 1) : null);
        var to = ToDate ?? (Year.HasValue ? new DateOnly(Year.Value, 12, 31) : null);
        Expression<Func<Project, bool>> period = FromDate.HasValue || ToDate.HasValue
            ? p => p.StartDate.HasValue && (from == null || p.StartDate >= from) && (to == null || p.StartDate <= to)
            : ProjectReportingScope.InPeriod(from, to);
        var cutoff = CutoffDate;
        return search.AndAlso(period).AndAlso(p =>
            (SalesUserId == null || p.SalesAccounts.Any(s => s.UserId == SalesUserId)) &&
            (Currency == null || p.Currency == Currency) &&
            (ScheduleStatus == null || p.ScheduleStatus == ScheduleStatus) &&
            (ManagerUserId == null || p.ManagerUserId == ManagerUserId) &&
            (CustomerPartnerId == null || p.CustomerPartnerId == CustomerPartnerId) &&
            (IsDigitalTransformation == null || (IsDigitalTransformation.Value
                ? p.CustomerPartner != null && p.CustomerPartner.IsDigitalTransformation
                : p.CustomerPartner == null || !p.CustomerPartner.IsDigitalTransformation)) &&
            (ProvinceId == null || (p.CustomerPartner != null && p.CustomerPartner.ProvinceId == ProvinceId)) &&
            (IndustryId == null || p.ProjectIndustries.Any(link => link.IndustryId == IndustryId && link.Industry.DeletedAt == null)) &&
            ((MinContractValue == null && MaxContractValue == null) ||
             (p.Contract != null &&
              (MinContractValue == null || p.Contract.ValueReports.Where(v => v.ReportDate <= cutoff && v.ChangedFields.Contains("ContractValue")).OrderByDescending(v => v.ReportDate).ThenByDescending(v => v.RecordedAt).ThenByDescending(v => v.Id).Select(v => v.ContractValue).FirstOrDefault() >= MinContractValue) &&
              (MaxContractValue == null || p.Contract.ValueReports.Where(v => v.ReportDate <= cutoff && v.ChangedFields.Contains("ContractValue")).OrderByDescending(v => v.ReportDate).ThenByDescending(v => v.RecordedAt).ThenByDescending(v => v.Id).Select(v => v.ContractValue).FirstOrDefault() <= MaxContractValue))));
    }
}

internal class ProjectFiltersValidator : AbstractValidator<ProjectFilters>
{
    public ProjectFiltersValidator()
    {
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100);
        RuleFor(x => x.SalesUserId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.SalesUserId.HasValue);
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$").When(x => x.Currency != null);
        RuleFor(x => x.Q).MaximumLength(2000);
        RuleFor(x => x.ScheduleStatus).IsEnumName(typeof(ScheduleStatus), caseSensitive: true);
        RuleFor(x => x.ManagerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.CustomerPartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.CustomerPartnerId.HasValue);
        RuleFor(x => x.ProvinceId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ProvinceId.HasValue);
        RuleFor(x => x.IndustryId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.IndustryId.HasValue);
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);
        RuleFor(x => x.MinContractValue).ProjectAmount();
        RuleFor(x => x.MaxContractValue).ProjectAmount();
        RuleFor(x => x.MaxContractValue).GreaterThanOrEqualTo(x => x.MinContractValue)
            .When(x => x.MinContractValue.HasValue && x.MaxContractValue.HasValue);
    }
}
