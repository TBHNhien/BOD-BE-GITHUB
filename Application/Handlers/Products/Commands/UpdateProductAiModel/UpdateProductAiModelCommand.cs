using System.Text.Json;
using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductAiModel;

public class UpdateProductAiModelCommand : IRequest<AppResponse<ProductAiModelResponse>>
{
    [JsonIgnore]
    public ulong ProductId { get; set; }

    [JsonIgnore]
    public ulong AiModelId { get; set; }

    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Provider { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string ModelName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? ExternalKey
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
    public string Status { get; set => field = value?.Trim().ToUpperInvariant() ?? string.Empty; } = string.Empty;
    public string? Description
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
    public decimal? InputPricePerMillion { get; set; }
    public decimal? CachedInputPricePerMillion { get; set; }
    public decimal? OutputPricePerMillion { get; set; }
    public string Currency
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? "USD" : value.Trim().ToUpperInvariant();
    } = "USD";
    public JsonElement? ExtraSettings { get; set; }
}
