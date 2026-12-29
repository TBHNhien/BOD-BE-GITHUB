using Application.Common.Localization;
using Domain.Entities.Business;
using FluentValidation;
namespace Application.Handlers.Projects.DTOs;

public class ProjectResourceItemRequest
{
    public ulong ResourceRoleId { get; set; }
    public int Quantity { get; set; }
    public decimal? UnitCostOverride { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class ProjectResourcesRequest
{
    private readonly HashSet<string> specifiedCosts = [];

    /// <summary>Dynamic role assignments referencing /api/resource-roles. Preferred over legacy flat role fields.</summary>
    public List<ProjectResourceItemRequest>? Items { get; set; }

    public int? Dev { get; set; }
    public int? Ba { get; set; }
    public int? Qa { get; set; }
    public int? Implementation { get; set; }
    public int? SupportOps { get; set; }
    public int? Pmo { get; set; }

    public decimal? DevCost { get; set => field = TrackCost(value); }
    public decimal? BaCost { get; set => field = TrackCost(value); }
    public decimal? QaCost { get; set => field = TrackCost(value); }
    public decimal? ImplementationCost { get; set => field = TrackCost(value); }
    public decimal? SupportOpsCost { get; set => field = TrackCost(value); }
    public decimal? PmoCost { get; set => field = TrackCost(value); }

    internal bool HasSpecifiedCost(string name) => specifiedCosts.Contains(name);

    private decimal? TrackCost(decimal? value, [System.Runtime.CompilerServices.CallerMemberName] string name = "")
    {
        specifiedCosts.Add(name);
        return value;
    }

    internal void Apply(Project p)
    {
        // Dynamic items are applied asynchronously via ProjectDossierService.ApplyResourcesAsync.
        if (Items != null) return;

        p.ResourceDev = Dev; p.ResourceBa = Ba; p.ResourceQa = Qa;
        p.ResourceImplementation = Implementation; p.ResourceSupportOps = SupportOps; p.ResourcePmo = Pmo;
        if (specifiedCosts.Contains(nameof(DevCost))) p.ResourceDevCost = DevCost;
        if (specifiedCosts.Contains(nameof(BaCost))) p.ResourceBaCost = BaCost;
        if (specifiedCosts.Contains(nameof(QaCost))) p.ResourceQaCost = QaCost;
        if (specifiedCosts.Contains(nameof(ImplementationCost))) p.ResourceImplementationCost = ImplementationCost;
        if (specifiedCosts.Contains(nameof(SupportOpsCost))) p.ResourceSupportOpsCost = SupportOpsCost;
        if (specifiedCosts.Contains(nameof(PmoCost))) p.ResourcePmoCost = PmoCost;
        var counts = new[] { Dev, Ba, Qa, Implementation, SupportOps, Pmo };
        p.Headcount = counts.All(x => x.HasValue) ? counts.Sum(x => x!.Value) : null;
    }
}
public class ProjectResourcesValidator : AbstractValidator<ProjectResourcesRequest>
{
    public ProjectResourcesValidator()
    {
        When(x => x.Items != null, () =>
        {
            RuleFor(x => x.Items!)
                .Must(items => items.All(i => i != null))
                .WithMessage(_ => L.Get("Project_ResourceAllocationInvalid"))
                .Must(items => items.Select(i => i.ResourceRoleId).Distinct().Count() == items.Count)
                .WithMessage(_ => L.Get("Project_DuplicateResourceRole"))
                .Must(items => items.Sum(i => (long)i.Quantity) <= int.MaxValue)
                .WithMessage(_ => L.Get("Project_ResourceTotalExceeded"));

            RuleForEach(x => x.Items!).ChildRules(item =>
            {
                item.RuleFor(i => i.ResourceRoleId).InclusiveBetween(1UL, (ulong)long.MaxValue);
                item.RuleFor(i => i.Quantity).GreaterThanOrEqualTo(0);
                item.RuleFor(i => i.UnitCostOverride).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
                item.RuleFor(i => i.Notes).MaximumLength(500);
            });
        });

        When(x => x.Items == null, () =>
        {
            RuleFor(x => x.Dev).GreaterThanOrEqualTo(0); RuleFor(x => x.Ba).GreaterThanOrEqualTo(0);
            RuleFor(x => x.Qa).GreaterThanOrEqualTo(0); RuleFor(x => x.Implementation).GreaterThanOrEqualTo(0);
            RuleFor(x => x.SupportOps).GreaterThanOrEqualTo(0); RuleFor(x => x.Pmo).GreaterThanOrEqualTo(0);
            RuleFor(x => x.DevCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x.BaCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x.QaCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x.ImplementationCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x.SupportOpsCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x.PmoCost).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
            RuleFor(x => x).Must(x => new[] { x.Dev, x.Ba, x.Qa, x.Implementation, x.SupportOps, x.Pmo }.Sum(n => (long)(n ?? 0)) <= int.MaxValue);
        });
    }
}
public record ProjectCostItem(string Category, decimal? Amount);
public class ProjectCostReportRequest
{
    public DateOnly? ReportDate { get; set; }
    public List<ProjectCostItem> Items { get; set; } = [];
    public string? Notes { get; set; }
}
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class ProjectFinancialDetailsRequest : ProjectDossierMutation
{
    public ProjectCostReportRequest? CostBreakdown { get; set; }
}
[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class ProjectDocumentRequest
{
    [System.Text.Json.Serialization.JsonIgnore] public ulong ProjectId { get; set; }
    public string? Reason { get; set; }
    // Recognize and ignore the legacy JSON field without exposing it in the API contract.
    [System.Text.Json.Serialization.JsonIgnore] public long ExpectedProjectRevision { get; set; }
    private readonly HashSet<string> specified = [];
    public ProjectDocumentType? Type { get; set => field = Track(value); }
    public ulong? FileAttachmentId { get; set => field = Track(value); }
    public ulong? PhaseId { get; set => field = Track(value); }
    public string? DisplayName { get; set => field = Track(value); }
    public string? DocumentStatus { get; set => field = Track(value); }
    public DateOnly? DocumentDate { get; set => field = Track(value); }
    public string? Notes { get; set => field = Track(value); }
    public bool? AllowAiRead { get; set => field = Track(value); }
    internal bool Specifies(string name) => specified.Contains(name);
    private T Track<T>(T value, [System.Runtime.CompilerServices.CallerMemberName] string name = "") { specified.Add(name); return value; }
}

public class ProjectProgressInput
{
    public DateOnly? ReportDate { get; set; }
    public decimal? ProgressPercent { get; set; }
    public decimal? PlannedProgressPercent { get; set; }
    public string ScheduleStatus { get; set; } = "NOT_ASSESSED";
    public string Summary { get; set; } = "";
    public string? Blockers { get; set; }
}
public class ProjectProgressInputValidator : AbstractValidator<ProjectProgressInput>
{
    public ProjectProgressInputValidator()
    {
        RuleFor(x => x.ReportDate).NotNull();
        RuleFor(x => x.ProgressPercent).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.PlannedProgressPercent).InclusiveBetween(0m, 100m).PrecisionScale(5, 2, true);
        RuleFor(x => x.ScheduleStatus).NotEmpty().IsEnumName(typeof(Domain.Enums.ScheduleStatus), true);
        RuleFor(x => x.Summary).MaximumLength(4000); RuleFor(x => x.Blockers).MaximumLength(4000);
    }
}
