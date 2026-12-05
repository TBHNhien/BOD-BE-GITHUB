namespace Domain.Entities.Business;

public class ProjectIndustry
{
    public ulong ProjectId { get; set; }
    public ulong IndustryId { get; set; }

    public Project Project { get; set; } = null!;
    public Industry Industry { get; set; } = null!;
}
