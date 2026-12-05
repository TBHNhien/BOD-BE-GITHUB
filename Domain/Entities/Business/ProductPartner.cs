namespace Domain.Entities.Business;

public class ProductPartner
{
    public ulong ProductId { get; set; }
    public ulong PartnerId { get; set; }
    public string RelationType { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Product Product { get; set; } = null!;
    public Partner Partner { get; set; } = null!;
}
