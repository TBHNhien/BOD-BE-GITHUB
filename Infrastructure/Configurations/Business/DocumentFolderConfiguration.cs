using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class DocumentFolderConfiguration : IEntityTypeConfiguration<DocumentFolder>
{
    public void Configure(EntityTypeBuilder<DocumentFolder> builder)
    {
        builder.ToTable("document_folders", table =>
        {
            table.HasCheckConstraint("ck_document_folders_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_document_folders_access_level", "access_level IN ('ALL','MANAGER','ADMIN','SUPER_ADMIN')");
            table.HasCheckConstraint("ck_document_folders_language", "language IN ('NONE','VI','EN','ZH')");
            table.HasCheckConstraint("ck_document_folders_source", "source IN ('MANUAL','SHAREPOINT')");
            table.HasCheckConstraint("ck_document_folders_sort_order", "sort_order >= 0");
            table.HasCheckConstraint("ck_document_folders_no_self_parent", "parent_id IS NULL OR parent_id <> id");
        });

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.Icon).HasMaxLength(50);
        builder.Property(x => x.AccessLevel).HasDefaultValue(DocumentAccessLevel.ALL).IsRequired();
        builder.Property(x => x.Language).HasDefaultValue(DocumentLanguage.NONE).IsRequired();
        builder.Property(x => x.Source).HasDefaultValue(DocumentSource.MANUAL).IsRequired();
        builder.Property(x => x.ExternalId).HasMaxLength(200);
        builder.Property(x => x.ExternalWebUrl).HasMaxLength(1000);
        builder.Property(x => x.SortOrder).HasDefaultValue(0).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasOne(x => x.Parent)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ParentId);
        builder.HasIndex(x => x.AccessLevel);
        builder.HasIndex(x => x.Source);
        builder.HasIndex(x => x.ExternalId)
            .IsUnique()
            .HasFilter("external_id IS NOT NULL AND deleted_at IS NULL");
        builder.HasIndex(x => new { x.IsActive, x.SortOrder, x.Name });
    }
}
