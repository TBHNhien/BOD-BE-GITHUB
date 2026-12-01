namespace Application.Common.Configs;

public class HrSyncConfig
{
    public const string SectionName = nameof(HrSyncConfig);

    public bool Enabled { get; set; }
    public string SourceName { get; set; } = "MebiRecruitment";
    public string BaseUrl { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public int TimeoutSeconds { get; set; } = 30;
    public int PageSize { get; set; } = 100;
    public string CronExpression { get; set; } = "0 0/15 * * * ?";
}
