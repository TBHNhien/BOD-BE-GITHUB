using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class OrgUnitConfiguration : IEntityTypeConfiguration<OrgUnit>
{
    public void Configure(EntityTypeBuilder<OrgUnit> builder)
    {
        builder.ToTable("org_units", table =>
        {
            table.HasCheckConstraint(
                "ck_org_units_code_name",
                "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_org_units_headcount_non_negative",
                "headcount >= 0");
            table.HasCheckConstraint(
                "ck_org_units_display_order_non_negative",
                "display_order >= 0");
        });

        builder.Property(e => e.Code).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.NameEn).HasMaxLength(200);
        builder.Property(e => e.Headcount).HasDefaultValue(0).IsRequired();
        builder.Property(e => e.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(e => e.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.ParentId);
        builder.HasIndex(e => new { e.IsActive, e.DisplayOrder });

        builder.HasOne(e => e.Parent)
            .WithMany(e => e.Children)
            .HasForeignKey(e => e.ParentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
