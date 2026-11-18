namespace Domain.Entities.Business;

public class ProjectProduct
{
    public ulong ProjectId { get; set; }
    public ulong ProductId { get; set; }
    public string RelationType { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }

    public Project Project { get; set; } = null!;
    public Product Product { get; set; } = null!;
}
