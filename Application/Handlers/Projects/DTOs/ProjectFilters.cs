using System.Linq.Expressions;
using Application.Common.Extensions;
using Application.Common.Helpers;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectFilters
{
    public string? Q { get; set => field = value?.Trim(); }
    public string? ScheduleStatus { get; set => field = value?.Trim(); }
    public ulong? ManagerUserId { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public ulong? IndustryId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public decimal? MinContractValue { get; set; }
    public decimal? MaxContractValue { get; set; }

    internal Expression<Func<Project, bool>> ToPredicate()
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(Q, p => p.Code, p => p.Name);
        return search.AndAlso(p =>
            (ScheduleStatus == null || p.ScheduleStatus == ScheduleStatus) &&
            (ManagerUserId == null || p.ManagerUserId == ManagerUserId) &&
            (CustomerPartnerId == null || p.CustomerPartnerId == CustomerPartnerId) &&
            (IndustryId == null || p.ProjectIndustries.Any(link => link.IndustryId == IndustryId && link.Industry.DeletedAt == null)) &&
            (FromDate == null || p.StartDate >= FromDate) &&
            (ToDate == null || p.StartDate <= ToDate) &&
            ((MinContractValue == null && MaxContractValue == null) ||
             (p.Contract != null &&
              (MinContractValue == null || ProjectContractFunctions.CurrentValue(p.Id) >= MinContractValue) &&
              (MaxContractValue == null || ProjectContractFunctions.CurrentValue(p.Id) <= MaxContractValue))));
    }
}

internal class ProjectFiltersValidator : AbstractValidator<ProjectFilters>
{
    public ProjectFiltersValidator()
    {
        RuleFor(x => x.Q).MaximumLength(2000);
        RuleFor(x => x.ScheduleStatus).IsEnumName(typeof(ScheduleStatus), caseSensitive: true);
        RuleFor(x => x.ManagerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.CustomerPartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.CustomerPartnerId.HasValue);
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
