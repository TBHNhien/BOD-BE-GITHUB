using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class ProductAiUsage : ModificationAuditedEntity
{
    public ulong ProductAiModelId { get; set; }
    public DateOnly UsageDate { get; set; }
    public string TaskName { get; set; } = string.Empty;
    public int RequestCount { get; set; }
    public int ErrorCount { get; set; }
    public long InputTokens { get; set; }
    public long CachedInputTokens { get; set; }
    public long OutputTokens { get; set; }
    public decimal InputCost { get; set; }
    public decimal CachedInputCost { get; set; }
    public decimal OutputCost { get; set; }
    public decimal Cost { get; set; }
    public string Currency { get; set; } = "USD";
    public string? Notes { get; set; }

    public ProductAiModel ProductAiModel { get; set; } = null!;
}
