using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class HrSyncLogConfiguration : IEntityTypeConfiguration<HrSyncLog>
{
    public void Configure(EntityTypeBuilder<HrSyncLog> builder)
    {
        builder.ToTable("hr_sync_logs", table =>
        {
            table.HasCheckConstraint(
                "ck_hr_sync_logs_counts_non_negative",
                "departments_upserted >= 0 AND departments_deactivated >= 0 AND employees_upserted >= 0");
        });

        builder.Property(e => e.ExternalSource).HasMaxLength(100).IsRequired();
        builder.Property(e => e.SyncType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.TriggerSource).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.StartedAt).IsRequired();
        builder.Property(e => e.ErrorMessage).HasMaxLength(4000);

        builder.HasIndex(e => new { e.ExternalSource, e.Status, e.CompletedAt });
        builder.HasIndex(e => e.StartedAt);
    }
}
