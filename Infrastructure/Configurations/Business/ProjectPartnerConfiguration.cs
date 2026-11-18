using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectPartnerConfiguration : IEntityTypeConfiguration<ProjectPartner>
{
    public void Configure(EntityTypeBuilder<ProjectPartner> builder)
    {
        builder.ToTable("project_partners", table =>
            table.HasCheckConstraint("ck_project_partners_relation_type", "relation_type ~ '[^[:space:]]'"));

        builder.HasKey(e => new { e.ProjectId, e.PartnerId, e.RelationType });
        builder.Property(e => e.RelationType).HasMaxLength(50);
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(e => e.Project)
            .WithMany(e => e.ProjectPartners)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Partner)
            .WithMany(e => e.ProjectPartners)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
