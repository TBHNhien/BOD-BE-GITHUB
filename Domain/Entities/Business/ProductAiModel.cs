using System.Text.Json;
using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class ProductAiModel : DeletionAuditedEntity
{
    public ulong ProductId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Provider { get; set; } = string.Empty;
    public string ModelName { get; set; } = string.Empty;
    public string? ExternalKey { get; set; }
    public string Status { get; set; } = string.Empty;
    public string? Description { get; set; }
    public decimal? InputPricePerMillion { get; set; }
    public decimal? CachedInputPricePerMillion { get; set; }
    public decimal? OutputPricePerMillion { get; set; }
    public string Currency { get; set; } = "USD";
    public JsonElement? ExtraSettings { get; set; }

    public Product Product { get; set; } = null!;
    public IList<ProductAiUsage> Usages { get; set; } = [];
}
