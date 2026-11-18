using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectConfigurationConfiguration : IEntityTypeConfiguration<ProjectConfiguration>
{
    public void Configure(EntityTypeBuilder<ProjectConfiguration> builder)
    {
        builder.ToTable("project_configurations", table =>
        {
            table.HasCheckConstraint("ck_project_configurations_progress_method", "progress_method ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_project_configurations_delay_warning_days", "delay_warning_days >= 0");
        });

        builder.HasKey(e => e.ProjectId);
        builder.Property(e => e.ProjectId).ValueGeneratedNever();
        builder.Property(e => e.ProgressMethod).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ExtraSettings).HasColumnType("jsonb");

        builder.HasOne(e => e.Project)
            .WithOne(e => e.Configuration)
            .HasForeignKey<ProjectConfiguration>(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
