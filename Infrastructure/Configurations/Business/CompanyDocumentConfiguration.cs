using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CompanyDocumentConfiguration : IEntityTypeConfiguration<CompanyDocument>
{
    public void Configure(EntityTypeBuilder<CompanyDocument> builder)
    {
        builder.ToTable("company_documents", table =>
        {
            table.HasCheckConstraint("ck_company_documents_title", "title ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_company_documents_file_name", "file_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_company_documents_file_type", "file_type ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_company_documents_file_size", "file_size >= 0");
            table.HasCheckConstraint("ck_company_documents_access_level", "access_level IN ('ALL','MANAGER','ADMIN','SUPER_ADMIN')");
            table.HasCheckConstraint("ck_company_documents_language", "language IN ('NONE','VI','EN','ZH')");
            table.HasCheckConstraint("ck_company_documents_source", "source IN ('MANUAL','SHAREPOINT')");
            table.HasCheckConstraint("ck_company_documents_source_ref",
                "(source = 'MANUAL' AND file_attachment_id IS NOT NULL) OR (source = 'SHAREPOINT' AND external_drive_id IS NOT NULL AND external_item_id IS NOT NULL)");
            table.HasCheckConstraint("ck_company_documents_sort_order", "sort_order >= 0");
        });

        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.Summary).HasMaxLength(2000);
        builder.Property(x => x.Source).HasDefaultValue(DocumentSource.MANUAL).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.FileType).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(255);
        builder.Property(x => x.FileSize).HasDefaultValue(0L).IsRequired();
        builder.Property(x => x.AccessLevel).HasDefaultValue(DocumentAccessLevel.ALL).IsRequired();
        builder.Property(x => x.Language).HasDefaultValue(DocumentLanguage.NONE).IsRequired();
        builder.Property(x => x.AllowAiRead).HasDefaultValue(true).IsRequired();
        builder.Property(x => x.ExternalDriveId).HasMaxLength(200);
        builder.Property(x => x.ExternalItemId).HasMaxLength(200);
        builder.Property(x => x.ExternalETag).HasMaxLength(200);
        builder.Property(x => x.ExternalWebUrl).HasMaxLength(1000);
        builder.Property(x => x.SortOrder).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(x => x.AiIndexedVersion).HasMaxLength(200);
        builder.Property(x => x.AiIndexDocumentId).HasMaxLength(100);
        builder.Property(x => x.AiIndexJobId).HasMaxLength(100);

        builder.HasOne(x => x.Folder)
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.FolderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FileAttachment)
            .WithMany()
            .HasForeignKey(x => x.FileAttachmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FileAttachmentId)
            .IsUnique()
            .HasFilter("file_attachment_id IS NOT NULL");
        builder.HasIndex(x => x.ExternalItemId)
            .IsUnique()
            .HasFilter("external_item_id IS NOT NULL AND deleted_at IS NULL");
        builder.HasIndex(x => x.FolderId);
        builder.HasIndex(x => x.FileType);
        builder.HasIndex(x => x.Source);
        builder.HasIndex(x => new { x.AllowAiRead, x.AccessLevel });
        builder.HasIndex(x => new { x.IsActive, x.SortOrder, x.Id });
    }
}
