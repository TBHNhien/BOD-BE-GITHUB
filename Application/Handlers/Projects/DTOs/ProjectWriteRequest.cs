using Application.Common.Constants;
using System.Text.Json;
using System.Text.Json.Serialization;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

public class ProjectWriteRequest
{
    public long ExpectedProjectRevision { get; set; }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = value?.Trim(); }
    public ulong? ManagerUserId { get; set; }
    public ulong? CustomerPartnerId
    {
        get;
        set
        {
            field = value;
            CustomerPartnerIdSpecified = true;
        }
    }
    [JsonIgnore]
    public bool CustomerPartnerIdSpecified { get; private set; }
    public string ArchitectureType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string TechnologyStack { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Objective { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string BusinessValue { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public int Headcount { get; set; }
    public decimal EstimatedManMonths { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? PlannedAcceptanceDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    public ulong[]? IndustryIds { get; set; }
    public ProjectConfigurationRequest? Configuration { get; set; }

    internal void ApplyTo(Project project)
    {
        project.Name = Name;
        project.Description = Description;
        project.ManagerUserId = ManagerUserId;
        if (CustomerPartnerIdSpecified)
            project.CustomerPartnerId = CustomerPartnerId;
        project.ArchitectureType = ArchitectureType;
        project.TechnologyStack = TechnologyStack;
        project.Objective = Objective;
        project.BusinessValue = BusinessValue;
        project.Headcount = Headcount;
        project.EstimatedManMonths = EstimatedManMonths;
        project.StartDate = StartDate!.Value;
        project.PlannedEndDate = PlannedEndDate;
        project.PlannedAcceptanceDate = PlannedAcceptanceDate;
        project.ActualEndDate = ActualEndDate;
    }
}

public class ProjectConfigurationRequest
{
    public string ProgressMethod { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public int DelayWarningDays { get; set; }
    public bool NotificationEnabled { get; set; }
    public JsonElement? ExtraSettings { get; set; }

    internal void ApplyTo(ProjectConfiguration configuration)
    {
        configuration.ProgressMethod = ProgressMethod;
        configuration.DelayWarningDays = DelayWarningDays;
        configuration.NotificationEnabled = NotificationEnabled;
        configuration.ExtraSettings = ExtraSettings;
    }
}

internal class ProjectWriteRequestValidator : AbstractValidator<ProjectWriteRequest>
{
    public ProjectWriteRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Description).MaximumLength(2000);
        RuleFor(x => x.ManagerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.CustomerPartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.CustomerPartnerId.HasValue);
        RuleFor(x => x.ArchitectureType).MaximumLength(100);
        RuleFor(x => x.TechnologyStack).MaximumLength(1000);
        RuleFor(x => x.Objective).MaximumLength(2000);
        RuleFor(x => x.BusinessValue).MaximumLength(2000);
        RuleFor(x => x.Headcount).GreaterThanOrEqualTo(0);
        RuleFor(x => x.EstimatedManMonths).GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);
        RuleFor(x => x.StartDate).NotNull();
        RuleFor(x => x.PlannedEndDate).GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.PlannedEndDate.HasValue);
        RuleFor(x => x.PlannedAcceptanceDate).GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.PlannedAcceptanceDate.HasValue);
        RuleFor(x => x.IndustryIds)
            .Must(ids => ids == null || ids.Distinct().Count() == ids.Length)
            .WithMessage(_ => MessageConstants.Validation.DuplicateIndustryIds);
        RuleForEach(x => x.IndustryIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Configuration!).ChildRules(configuration =>
        {
            configuration.RuleFor(x => x.ProgressMethod).NotEmpty().MaximumLength(50);
            configuration.RuleFor(x => x.DelayWarningDays).GreaterThanOrEqualTo(0);
        });
    }
}
