namespace Domain.Entities.Business;

public class ProductIndustry
{
    public ulong ProductId { get; set; }
    public ulong IndustryId { get; set; }

    public Product Product { get; set; } = null!;
    public Industry Industry { get; set; } = null!;
}
