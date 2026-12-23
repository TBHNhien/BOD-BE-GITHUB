namespace Application.Common.Configs;

public class MailConfig
{
    public string BaseUrl { get; set; } = "https://api.postmarkapp.com";
    public required string ServerToken { get; set; }
    public string MessageStream { get; set; } = "outbound";
    public required string SenderEmail { get; set; }
    public required string SenderName { get; set; }
}