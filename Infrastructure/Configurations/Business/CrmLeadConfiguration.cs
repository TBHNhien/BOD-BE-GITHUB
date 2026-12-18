using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CrmLeadConfiguration : IEntityTypeConfiguration<CrmLead>
{
    public void Configure(EntityTypeBuilder<CrmLead> builder)
    {
        builder.ToTable("crm_leads", table =>
        {
            table.HasCheckConstraint(
                "ck_crm_leads_code_company_name",
                "code ~ '[^[:space:]]' AND company_name ~ '[^[:space:]]'");
        });

        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(250);
        builder.Property(e => e.CompanyName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.ContactName).HasMaxLength(200);
        builder.Property(e => e.Email).HasMaxLength(254);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.Source).HasMaxLength(50).IsRequired();
        builder.Property(e => e.NeedDescription).HasMaxLength(2000).IsRequired();
        builder.Property(e => e.Priority).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(4000);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.ConvertedAt);
        builder.HasIndex(e => e.Priority);
        builder.HasIndex(e => e.Source);
        builder.HasIndex(e => e.IndustryId);
        builder.HasIndex(e => e.OwnerUserId);
        builder.HasIndex(e => e.PartnerId);
        builder.HasIndex(e => e.Email);

        builder.HasOne(e => e.Industry)
            .WithMany()
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.OwnerUser)
            .WithMany()
            .HasForeignKey(e => e.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Partner)
            .WithMany(p => p.Leads)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
