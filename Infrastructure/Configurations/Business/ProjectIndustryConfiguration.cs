using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectIndustryConfiguration : IEntityTypeConfiguration<ProjectIndustry>
{
    public void Configure(EntityTypeBuilder<ProjectIndustry> builder)
    {
        builder.ToTable("project_industries");
        builder.HasKey(e => new { e.ProjectId, e.IndustryId });

        builder.HasOne(e => e.Project)
            .WithMany(e => e.ProjectIndustries)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Industry)
            .WithMany(e => e.ProjectIndustries)
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
