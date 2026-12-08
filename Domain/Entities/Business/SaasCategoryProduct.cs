namespace Domain.Entities.Business;

public class SaasCategoryProduct
{
    public ulong SaasCategoryId { get; set; }
    public ulong ProductId { get; set; }
    /// <summary>Optional MRR/ARR revenue allocation percentage (0..100] within a combo package. Null means split evenly.</summary>
    public decimal? RevenueSharePercent { get; set; }
    public DateTime CreatedAt { get; set; }

    public SaasCategory SaasCategory { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
