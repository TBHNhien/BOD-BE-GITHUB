using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectMilestoneConfiguration : IEntityTypeConfiguration<ProjectMilestone>
{
    public void Configure(EntityTypeBuilder<ProjectMilestone> builder)
    {
        builder.ToTable("project_phase_milestones", table =>
        {
            table.HasCheckConstraint("ck_project_phase_milestones_type", "type BETWEEN 1 AND 5");
            table.HasCheckConstraint("ck_project_phase_milestones_status", "status BETWEEN 1 AND 3");
        });
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.Type).HasConversion<int>().Metadata.SetMaxLength(null);
        builder.HasIndex(e => new { e.PhaseId, e.Type }).IsUnique();
        builder.HasOne<ProjectPhase>().WithMany(p => p.Milestones).HasForeignKey(e => e.PhaseId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
