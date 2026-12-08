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
    public decimal? ReceivedAmount { get; set => field = Track(value); }
    internal static readonly IReadOnlyDictionary<string, string> StorageFields = new Dictionary<string, string>
    {
        [nameof(ReceivedAmount)] = "ReceivedAmountCumulative"
    };
    public string? Notes { get; set; }
    internal string[] ChangedFields => specified.ToArray();
    internal bool Specifies(string name) => specified.Contains(name);
    private T Track<T>(T value, [CallerMemberName] string name = "") { specified.Add(name); return value; }
}
