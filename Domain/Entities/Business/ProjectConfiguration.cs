using System.Text.Json;

namespace Domain.Entities.Business;

public class ProjectConfiguration
{
    public ulong ProjectId { get; set; }
    public string ProgressMethod { get; set; } = string.Empty;
    public int DelayWarningDays { get; set; }
    public bool NotificationEnabled { get; set; }
    public JsonElement? ExtraSettings { get; set; }

    public Project Project { get; set; } = null!;
}
