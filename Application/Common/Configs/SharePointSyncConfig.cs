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
    public string CronExpression { get; set; } = "0 0 8 * * ?";
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
    public bool WebhookEnabled { get; set; }
    public string? WebhookNotificationUrl { get; set; }
    public string? WebhookClientState { get; set; }
    public int WebhookDebounceSeconds { get; set; } = 15;
    public string WebhookRenewCronExpression { get; set; } = "0 0 */12 * * ?";
    public int WebhookSubscriptionLifetimeHours { get; set; } = 66;
    public int WebhookRenewBeforeExpiryHours { get; set; } = 24;
}
