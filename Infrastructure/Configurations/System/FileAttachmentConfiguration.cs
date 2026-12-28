using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class FileAttachmentConfiguration : IEntityTypeConfiguration<FileAttachment>
{
    public void Configure(EntityTypeBuilder<FileAttachment> builder)
    {
        builder.HasIndex(e => new { e.OwnerProjectId, e.Id }).IsUnique();
        builder.HasOne<Domain.Entities.Business.Project>().WithMany().HasForeignKey(e => e.OwnerProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.OwnerProductId, e.Id }).IsUnique();
        builder.HasOne<Domain.Entities.Business.Product>().WithMany().HasForeignKey(e => e.OwnerProductId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("file_attachments", t => t.HasCheckConstraint("ck_file_attachments_scope",
            "(access_scope = 'SHARED' AND owner_project_id IS NULL AND owner_product_id IS NULL) OR (access_scope = 'PROJECT_PRIVATE' AND owner_project_id IS NOT NULL AND owner_product_id IS NULL AND storage_type = 'ProjectPrivate') OR (access_scope = 'ACCOUNTING_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AccountingPrivate') OR (access_scope = 'DOCUMENT_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'DocumentPrivate') OR (access_scope = 'PRODUCT_PRIVATE' AND owner_product_id IS NOT NULL AND owner_project_id IS NULL AND storage_type = 'ProductPrivate') OR (access_scope = 'AOP_PRIVATE' AND owner_project_id IS NULL AND owner_product_id IS NULL AND storage_type = 'AopPrivate')"));
        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}
