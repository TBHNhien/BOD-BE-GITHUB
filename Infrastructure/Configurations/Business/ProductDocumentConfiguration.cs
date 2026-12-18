using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductDocumentConfiguration :
    IEntityTypeConfiguration<ProductDocument>,
    IEntityTypeConfiguration<ProductDocumentUploadBatch>
{
    public void Configure(EntityTypeBuilder<ProductDocument> b)
    {
        b.ToTable("product_documents");
        b.Property(x => x.Type).HasMaxLength(30);
        b.Property(x => x.DisplayName).HasMaxLength(255).IsRequired();
        b.Property(x => x.DocumentDate).HasColumnType("date");
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.AllowAiRead).HasDefaultValue(true).IsRequired();

        b.HasOne(x => x.Product)
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.File)
            .WithMany()
            .HasForeignKey(x => x.FileAttachmentId)
            .OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ProductId, x.Type });
        b.HasIndex(x => new { x.ProductId, x.FileAttachmentId })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");
    }

    public void Configure(EntityTypeBuilder<ProductDocumentUploadBatch> b)
    {
        b.ToTable("product_document_upload_batches");
        b.HasIndex(x => new { x.ProductId, x.OperationId }).IsUnique();
        b.Property(x => x.PayloadHash).HasMaxLength(64);
        b.HasOne<Product>().WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
