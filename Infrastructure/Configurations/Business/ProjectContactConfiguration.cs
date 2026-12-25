using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectContactConfiguration : IEntityTypeConfiguration<ProjectContact>
{
    public void Configure(EntityTypeBuilder<ProjectContact> builder)
    {
        builder.ToTable("project_contacts");
        builder.HasKey(e => new { e.ProjectId, e.PartnerContactId });

        builder.HasIndex(e => e.PartnerContactId);

        builder.HasOne(e => e.Project)
            .WithMany(p => p.ProjectContacts)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.PartnerContact)
            .WithMany(c => c.ProjectContacts)
            .HasForeignKey(e => e.PartnerContactId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
