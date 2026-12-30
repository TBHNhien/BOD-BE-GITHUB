namespace Application.Common.Configs;

public class DocumentCleanupConfig
{
    public const string SectionName = "DocumentCleanup";
    public const string DefaultCronExpression = "0 0 3 * * ?";

    public bool Enabled { get; set; } = true;
    public int RetentionDays { get; set; } = 30;
    public int BatchSize { get; set; } = 100;
    public string CronExpression { get; set; } = DefaultCronExpression;
    public string TimeZoneId { get; set; } = "Asia/Ho_Chi_Minh";
}
