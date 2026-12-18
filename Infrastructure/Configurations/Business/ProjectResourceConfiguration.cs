using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectResourceConfiguration : IEntityTypeConfiguration<ProjectResource>
{
    public void Configure(EntityTypeBuilder<ProjectResource> builder)
    {
        builder.ToTable("project_resources", table =>
        {
            table.HasCheckConstraint("ck_project_resources_quantity", "quantity >= 0");
            table.HasCheckConstraint("ck_project_resources_unit_cost_override",
                "unit_cost_override IS NULL OR (unit_cost_override >= 0 AND unit_cost_override <> 'NaN'::numeric)");
        });

        builder.Property(x => x.UnitCostOverride).HasPrecision(19, 2);
        builder.Property(x => x.Notes).HasMaxLength(500);

        builder.HasIndex(x => new { x.ProjectId, x.ResourceRoleId }).IsUnique();
        builder.HasIndex(x => x.ResourceRoleId);

        builder.HasOne(x => x.Project)
            .WithMany(p => p.Resources)
            .HasForeignKey(x => x.ProjectId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.ResourceRole)
            .WithMany(r => r.ProjectResources)
            .HasForeignKey(x => x.ResourceRoleId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
