namespace Domain.Entities.Business;

public class ProjectPartner
{
    public ulong ProjectId { get; set; }
    public ulong PartnerId { get; set; }
    public string RelationType { get; set; } = string.Empty;
    public string? Notes { get; set; }
    public DateTime CreatedAt { get; set; }

    public Project Project { get; set; } = null!;
    public Partner Partner { get; set; } = null!;
}
