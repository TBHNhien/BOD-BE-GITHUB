using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class DigitalTransformationRevenueConfiguration : IEntityTypeConfiguration<DigitalTransformationRevenue>
{
    public void Configure(EntityTypeBuilder<DigitalTransformationRevenue> builder)
    {
        builder.ToTable("digital_transformation_revenues", table =>
        {
            table.HasCheckConstraint(
                "ck_digital_transformation_revenues_period",
                "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1");
            table.HasCheckConstraint(
                "ck_digital_transformation_revenues_revenue",
                "revenue >= 0 AND revenue <> 'NaN'::numeric");
        });

        builder.Property(e => e.ProvinceId).IsRequired();
        builder.Property(e => e.PeriodStart).HasColumnType("date").IsRequired();
        builder.Property(e => e.Revenue).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(1000);

        builder.HasIndex(e => new { e.ProvinceId, e.PeriodStart })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.HasIndex(e => e.PeriodStart);
        builder.HasIndex(e => e.ProvinceId);

        builder.HasOne(e => e.Province)
            .WithMany()
            .HasForeignKey(e => e.ProvinceId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
