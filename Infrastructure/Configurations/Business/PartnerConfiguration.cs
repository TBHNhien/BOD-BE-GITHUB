using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class PartnerConfiguration : IEntityTypeConfiguration<Partner>
{
    public void Configure(EntityTypeBuilder<Partner> builder)
    {
        builder.ToTable("partners", table =>
        {
            table.HasCheckConstraint("ck_partners_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_partners_type_status", "partner_type ~ '[^[:space:]]' AND status ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_partners_dt_province", "NOT is_digital_transformation OR province_id IS NOT NULL");
        });

        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.PartnerType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ContactName).HasMaxLength(200);
        builder.Property(e => e.Email).HasMaxLength(254);
        builder.Property(e => e.Phone).HasMaxLength(32);
        builder.Property(e => e.Address).HasMaxLength(500);
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.TaxCode).HasMaxLength(50);
        builder.Property(e => e.IsCustomer).HasDefaultValue(false).IsRequired();
        builder.Property(e => e.IsDigitalTransformation).HasDefaultValue(false).IsRequired();
        builder.Property(e => e.OnboardedDate).HasColumnType("date");

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.IsCustomer);
        builder.HasIndex(e => e.IsDigitalTransformation);
        builder.HasIndex(e => e.ProvinceId);
        builder.HasIndex(e => e.ProvinceId)
            .HasDatabaseName("ix_partners_dt_province_id")
            .IsUnique()
            .HasFilter("is_digital_transformation = true AND deleted_at IS NULL");
        builder.HasIndex(e => e.IndustryId);
        builder.HasIndex(e => e.OwnerUserId);

        builder.HasOne(e => e.Province)
            .WithMany()
            .HasForeignKey(e => e.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Industry)
            .WithMany()
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.OwnerUser)
            .WithMany()
            .HasForeignKey(e => e.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
