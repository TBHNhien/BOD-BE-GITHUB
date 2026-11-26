using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductAiUsage;

public class UpdateProductAiUsageCommand : IRequest<AppResponse<ProductAiUsageResponse>>
{
    [JsonIgnore]
    public ulong ProductId { get; set; }

    [JsonIgnore]
    public ulong UsageId { get; set; }

    public ulong ProductAiModelId { get; set; }
    public DateOnly UsageDate { get; set; }
    public string TaskName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public int RequestCount { get; set; }
    public int ErrorCount { get; set; }
    public long InputTokens { get; set; }
    public long CachedInputTokens { get; set; }
    public long OutputTokens { get; set; }
    public decimal? Cost { get; set; }
    public string? Currency
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }
    public string? Notes
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
