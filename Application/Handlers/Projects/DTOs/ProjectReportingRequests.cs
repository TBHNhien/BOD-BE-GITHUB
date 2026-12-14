using Domain.Entities.Business;
using FluentValidation;
namespace Application.Handlers.Projects.DTOs;

public class ProjectResourcesRequest
{
    public int? Dev { get; set; }
    public int? Ba { get; set; }
    public int? Qa { get; set; }
    public int? Implementation { get; set; }
    public int? SupportOps { get; set; }
    public int? Pmo { get; set; }
    internal void Apply(Project p)
    {
        p.ResourceDev = Dev; p.ResourceBa = Ba; p.ResourceQa = Qa;
        p.ResourceImplementation = Implementation; p.ResourceSupportOps = SupportOps; p.ResourcePmo = Pmo;
        var counts = new[] { Dev, Ba, Qa, Implementation, SupportOps, Pmo };
        p.Headcount = counts.All(x => x.HasValue) ? counts.Sum(x => x!.Value) : null;
    }
}
public class ProjectResourcesValidator : AbstractValidator<ProjectResourcesRequest>
{
    public ProjectResourcesValidator()
    {
        RuleFor(x => x.Dev).GreaterThanOrEqualTo(0); RuleFor(x => x.Ba).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Qa).GreaterThanOrEqualTo(0); RuleFor(x => x.Implementation).GreaterThanOrEqualTo(0);
        RuleFor(x => x.SupportOps).GreaterThanOrEqualTo(0); RuleFor(x => x.Pmo).GreaterThanOrEqualTo(0);
        RuleFor(x => x).Must(x => new[] { x.Dev, x.Ba, x.Qa, x.Implementation, x.SupportOps, x.Pmo }.Sum(n => (long)(n ?? 0)) <= int.MaxValue);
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
