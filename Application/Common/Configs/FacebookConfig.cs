namespace Application.Common.Configs;

public class FacebookConfig
{
    public string VerifyToken { get; set; } = string.Empty;
    public string PageAccessToken { get; set; } = string.Empty;
    public string PersonasId { get; set; } = string.Empty;
    public string PageId { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://graph.facebook.com/v22.0";
}
