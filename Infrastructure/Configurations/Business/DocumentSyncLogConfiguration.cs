using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class DocumentSyncLogConfiguration : IEntityTypeConfiguration<DocumentSyncLog>
{
    public void Configure(EntityTypeBuilder<DocumentSyncLog> builder)
    {
        builder.ToTable("document_sync_logs", table =>
        {
            table.HasCheckConstraint("ck_document_sync_logs_status", "status IN ('RUNNING','SUCCESS','FAILED')");
        });

        builder.Property(x => x.TriggerSource).HasMaxLength(30).HasDefaultValue("MANUAL").IsRequired();
        builder.Property(x => x.Status).HasDefaultValue(DocumentSyncStatus.RUNNING).IsRequired();
        builder.Property(x => x.ErrorMessage).HasMaxLength(2000);

        builder.HasIndex(x => x.Status);
        builder.HasIndex(x => x.StartedAt);
    }
}
