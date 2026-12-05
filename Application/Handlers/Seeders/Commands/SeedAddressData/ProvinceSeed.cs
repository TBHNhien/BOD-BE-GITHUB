using System.Text.Json.Serialization;

namespace Application.Handlers.Seeders.Commands.SeedAddressData;

public class ProvinceSeed
{
    [JsonPropertyName("code")]
    public string Code { get; set; } = null!;

    [JsonPropertyName("name")]
    public string Name { get; set; } = null!;

    [JsonPropertyName("name_with_type")]
    public string NameWithType { get; set; } = null!;

    [JsonPropertyName("type")]
    public string RawType { get; set; } = null!;

    [JsonIgnore]
    public string Type
    {
        get
        {
            if (string.IsNullOrWhiteSpace(NameWithType) || string.IsNullOrWhiteSpace(Name))
                return RawType ?? string.Empty;

            if (NameWithType.EndsWith(Name))
            {
                var len = NameWithType.Length - Name.Length;
                return NameWithType.Substring(0, len).Trim();
            }

            return RawType ?? string.Empty;
        }
    }
}