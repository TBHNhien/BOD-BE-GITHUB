using Microsoft.AspNetCore.Mvc;
using System.Text.Json.Serialization;

namespace Application.Common.Models;

public record FacebookVerifyDto(
    [FromQuery(Name = "hub.mode")] string Mode,
    [FromQuery(Name = "hub.verify_token")] string Token,
    [FromQuery(Name = "hub.challenge")] string Challenge
);

public class FacebookWebhookRequest
{
    public string Object { get; set; } = string.Empty;
    public List<FacebookEntry> Entry { get; set; } = [];
}

public class FacebookEntry
{
    public string Id { get; set; } = string.Empty; // Page ID
    public List<FacebookMessaging> Messaging { get; set; } = [];
}

public class FacebookMessaging
{
    [JsonPropertyName("sender")]
    public FacebookSender Sender { get; set; } = new();

    [JsonPropertyName("message")]
    public FacebookMessage? Message { get; set; }
}

public class FacebookSender 
{ 
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty; 
}

public class FacebookMessage 
{ 
    [JsonPropertyName("text")]
    public string Text { get; set; } = string.Empty;

    [JsonPropertyName("is_echo")]
    public bool IsEcho { get; set; } = false; // ✅ Thêm
}

public class FacebookUserProfile
{
    [JsonPropertyName("name")]
    public string FullName { get; set; } = string.Empty;

    [JsonPropertyName("picture")]
    public FacebookPicture? Picture { get; set; }

    public string? AvatarUrl => Picture?.Data?.Url;
}

public class FacebookPicture
{
    [JsonPropertyName("data")]
    public FacebookPictureData? Data { get; set; }
}

public class FacebookPictureData
{
    [JsonPropertyName("url")]
    public string? Url { get; set; }
}