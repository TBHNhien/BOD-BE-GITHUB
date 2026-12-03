using Domain.Entities.Base;

namespace Domain.Entities.Business;

public class ProjectSow : DeletionAuditedEntity
{
    public ulong ProjectId { get; set; }
    public string? Number { get; set; }
    public string? NormalizedNumber { get; set; }
    public ulong? CurrentVersionId { get; set; }
    public ProjectContract Contract { get; set; } = null!;
    public IList<ProjectSowVersion> Versions { get; set; } = [];
}
