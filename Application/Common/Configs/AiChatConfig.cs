namespace Application.Common.Configs;

public class AiChatConfig
{
    public const string SectionName = "AiChat";
    public const int DefaultTimeoutSeconds = 60;

    public string BaseUrl { get; set; } = "https://ai-agents.mebisoft.vn";
    public string Model { get; set; } = "agent/bod-assistant";
    public string? ApiKey { get; set; }
    public int TimeoutSeconds { get; set; } = DefaultTimeoutSeconds;

    /// <summary>
    /// When not empty, the assistant's send_email tool only sends to these addresses or domains (entries starting with @).
    /// Use it on local and test servers so an approved email cannot reach a real customer.
    /// </summary>
    public List<string> EmailRecipientAllowlist { get; set; } = [];
}
