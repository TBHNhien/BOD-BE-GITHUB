namespace Application.Common.Configs;

public class SharePointSyncConfig
{
    public const string SectionName = "SharePointSync";

    public bool Enabled { get; set; }
    public string? TenantId { get; set; }
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string? SiteHostname { get; set; }
    public string? SitePath { get; set; }
    public string DriveName { get; set; } = "Documents";
    public string? RootFolderPath { get; set; }
    public int TimeoutSeconds { get; set; } = 60;
}
