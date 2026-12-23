using Application.Common.Constants;
using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Handlers.Projects.Services;
using Domain.Entities.Business;
using Domain.Exceptions;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProjectWriteRequest
{
    public string? Reason { get; set; }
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

    /// <summary>On update, omit to keep the existing name or send null to clear it.</summary>
    public string? CustomerRepresentativeName
    {
        get;
        set
        {
            field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            CustomerRepresentativeNameSpecified = true;
        }
    }
    [JsonIgnore]
    public bool CustomerRepresentativeNameSpecified { get; private set; }

    public string ArchitectureType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string TechnologyStack { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Objective { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string BusinessValue { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Status { get; set; }
    public string? Currency { get; set => field = value?.Trim().ToUpperInvariant(); }
    public bool? ReceiptsIncludeVat { get; set; }
    public ulong[]? SalesUserIds { get; set; }
    /// <summary>Legacy product links are accepted only when they match the existing implementation links.</summary>
    public ProjectProductLinkRequest[]? Products { get; set; }
    public ProjectProgressInput? ProgressReport { get; set; }
    public ProjectResourcesRequest? Resources { get; set; }
    public ProjectContractRequest? Contract { get; set; }
    public DateOnly? ActualStartDate { get; set; }
    public decimal? EstimatedManMonths { get; set; }
    /// <summary>One-off sales commission. On update, omit to keep the existing amount or send null to clear it.</summary>
    public decimal? CommissionAmount
    {
        get;
        set
        {
            field = value;
            CommissionAmountSpecified = true;
        }
    }
    [JsonIgnore]
    public bool CommissionAmountSpecified { get; private set; }
    /// <summary>Sales commission percentage (0-100), stored independently from <see cref="CommissionAmount"/>. On update, omit to keep the existing value or send null to clear it.</summary>
    public decimal? CommissionPercent
    {
        get;
        set
        {
            field = value;
            CommissionPercentSpecified = true;
        }
    }
    [JsonIgnore]
    public bool CommissionPercentSpecified { get; private set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? PlannedAcceptanceDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }
    /// <summary>At most one industry. On update, null preserves existing links; an empty array clears them.</summary>
    public ulong[]? IndustryIds { get; set; }
    public ProjectConfigurationRequest? Configuration { get; set; }

    internal void ApplyTo(Project project)
    {
        project.Name = Name;
        project.Description = Description;
        project.ManagerUserId = ManagerUserId;
        if (CustomerPartnerIdSpecified)
            project.CustomerPartnerId = CustomerPartnerId;
        if (CustomerRepresentativeNameSpecified)
            project.CustomerRepresentativeName = CustomerRepresentativeName;
        project.ArchitectureType = ArchitectureType;
        project.TechnologyStack = TechnologyStack;
        project.Objective = Objective;
        project.BusinessValue = BusinessValue;
        if (Status != null) project.Status = Status;
        if (Currency != null) project.Currency = Currency;
        if (ReceiptsIncludeVat.HasValue) project.ReceiptsIncludeVat = ReceiptsIncludeVat.Value;
        project.ActualStartDate = ActualStartDate;
        Resources?.Apply(project);
        project.EstimatedManMonths = EstimatedManMonths;
        if (CommissionAmountSpecified)
            project.CommissionAmount = CommissionAmount;
        if (CommissionPercentSpecified)
            project.CommissionPercent = CommissionPercent;
        project.StartDate = StartDate;
        project.PlannedEndDate = PlannedEndDate;
        project.PlannedAcceptanceDate = PlannedAcceptanceDate;
        project.ActualEndDate = ActualEndDate;
        // The commission is booked in the start month, so without a start date it would never reach a report.
        if (project.CommissionAmount > 0 && ProjectFinancials.CommissionDate(project) == null)
            throw new ProjectDossierException(400, MessageConstants.Project.CommissionStartDateRequired);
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
        RuleFor(x => x.CustomerRepresentativeName).ProjectText(200);
        RuleFor(x => x.ArchitectureType).MaximumLength(100);
        RuleFor(x => x.TechnologyStack).MaximumLength(1000);
        RuleFor(x => x.Objective).MaximumLength(2000);
        RuleFor(x => x.BusinessValue).MaximumLength(2000);
        RuleFor(x => x.Status).IsEnumName(typeof(Domain.Enums.ProjectStatus), true).When(x => x.Status != null);
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$").When(x => x.Currency != null);
        RuleFor(x => x.SalesUserIds).Must(x => x == null || x.Distinct().Count() == x.Length);
        RuleForEach(x => x.SalesUserIds).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Products).Must(x => x == null || x.All(i => i != null) && x.Select(i => (i.ProductId, i.RelationType)).Distinct().Count() == x.Length);
        RuleForEach(x => x.Products).ChildRules(v => { v.RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue); v.RuleFor(x => x.RelationType).NotEmpty().MaximumLength(50); });
        RuleFor(x => x.Resources!).SetValidator(new ProjectResourcesValidator()).When(x => x.Resources != null);
        RuleFor(x => x.ProgressReport!).SetValidator(new ProjectProgressInputValidator()).When(x => x.ProgressReport != null);
        RuleFor(x => x.Contract!).SetValidator(new ProjectContractRequestValidator()).When(x => x.Contract != null);
        RuleFor(x => x.ActualEndDate).GreaterThanOrEqualTo(x => x.ActualStartDate).When(x => x.ActualEndDate.HasValue && x.ActualStartDate.HasValue);
        RuleFor(x => x.CommissionAmount).ProjectAmount();
        RuleFor(x => x.CommissionPercent).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.EstimatedManMonths).GreaterThanOrEqualTo(0).PrecisionScale(12, 2, true);

        RuleFor(x => x.PlannedEndDate).GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.PlannedEndDate.HasValue);
        RuleFor(x => x.PlannedAcceptanceDate).GreaterThanOrEqualTo(x => x.StartDate)
            .When(x => x.StartDate.HasValue && x.PlannedAcceptanceDate.HasValue);
        RuleFor(x => x.IndustryIds)
            .Must(ids => ids == null || ids.Length <= 1)
            .WithMessage(_ => MessageConstants.Validation.ProjectSingleIndustry);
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
