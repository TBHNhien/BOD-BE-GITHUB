using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class SharePointSyncSetting : ModificationAuditedEntity
{
    public string SharePointUrl { get; set; } = string.Empty;
    public string SiteHostname { get; set; } = string.Empty;
    public string SitePath { get; set; } = string.Empty;
    public string DriveName { get; set; } = "Documents";
    public string? RootFolderPath { get; set; }
    public bool IsEnabled { get; set; } = true;
    public bool IsActive { get; set; } = true;
}
