using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
namespace Application.Handlers.Projects.DTOs;

public class ProjectDossierMutation
{
    [JsonIgnore] public ulong ProjectId { get; set; }
    public long ExpectedProjectRevision { get; set; }
    public string? Reason { get; set; }
}

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public class ProjectFinanceUpdateRequest : ProjectDossierMutation
{
    private readonly HashSet<string> specified = [];
    [JsonIgnore] public ulong PhaseId { get; set; }
    public DateOnly? ReportDate { get; set; }
    public decimal? BudgetCost { get; set => field = Track(value); }
    public decimal? ActualCostCumulative { get; set => field = Track(value); }
    public decimal? EstimatedRemainingCost { get; set => field = Track(value); }
    public decimal? RecognizedRevenueCumulative { get; set => field = Track(value); }
    public decimal? ReceivedAmountCumulative { get; set => field = Track(value); }
    public decimal? PaidCostCumulative { get; set => field = Track(value); }
    public string? Notes { get; set; }
    internal string[] ChangedFields => specified.ToArray();
    internal bool Specifies(string name) => specified.Contains(name);
    private T Track<T>(T value, [CallerMemberName] string name = "") { specified.Add(name); return value; }
}
