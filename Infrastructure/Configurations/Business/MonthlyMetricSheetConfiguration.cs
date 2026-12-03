using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class MonthlyMetricSheetConfiguration : IEntityTypeConfiguration<MonthlyMetricSheet>
{
    public void Configure(EntityTypeBuilder<MonthlyMetricSheet> builder)
    {
        builder.ToTable("monthly_metric_sheets", table =>
        {
            table.HasCheckConstraint(
                "ck_monthly_metric_sheets_period",
                "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1");
            table.HasCheckConstraint(
                "ck_monthly_metric_sheets_closing_status",
                "closing_status IS NULL OR section = 'BALANCE_SHEET'");
        });

        builder.Property(e => e.PeriodStart).HasColumnType("date").IsRequired();
        builder.Property(e => e.Section).HasMaxLength(30).IsRequired();
        builder.Property(e => e.ClosingStatus).HasMaxLength(10);
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasIndex(e => new { e.PeriodStart, e.Section }).IsUnique();
    }
}

public class MonthlyMetricValueConfiguration : IEntityTypeConfiguration<MonthlyMetricValue>
{
    public void Configure(EntityTypeBuilder<MonthlyMetricValue> builder)
    {
        builder.ToTable("monthly_metric_values", table =>
            table.HasCheckConstraint("ck_monthly_metric_values_value", "value <> 'NaN'::numeric"));

        builder.HasKey(e => new { e.SheetId, e.MetricCode });
        builder.Property(e => e.MetricCode).HasMaxLength(60).IsRequired();
        builder.Property(e => e.Value).HasPrecision(19, 2).IsRequired();

        builder.HasOne(e => e.Sheet).WithMany(e => e.Values)
            .HasForeignKey(e => e.SheetId).OnDelete(DeleteBehavior.Cascade);
    }
}
