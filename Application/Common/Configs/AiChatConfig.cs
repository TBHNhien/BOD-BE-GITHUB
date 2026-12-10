namespace Application.Common.Configs;

public class AiChatConfig
{
    public const string SectionName = "AiChat";
    public const int DefaultTimeoutSeconds = 60;

    public string BaseUrl { get; set; } = "https://ai-agents.mebisoft.vn";
    public string Model { get; set; } = "agent/bod-assistant";
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;
}
