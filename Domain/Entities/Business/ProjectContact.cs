namespace Domain.Entities.Business;

public class ProjectContact
{
    public ulong ProjectId { get; set; }
    public ulong PartnerContactId { get; set; }
    public DateTime CreatedAt { get; set; }

    public Project Project { get; set; } = null!;
    public PartnerContact PartnerContact { get; set; } = null!;
}
