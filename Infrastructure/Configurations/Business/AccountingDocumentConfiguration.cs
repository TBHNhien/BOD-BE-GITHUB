using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AccountingDocumentConfiguration : IEntityTypeConfiguration<AccountingDocument>
{
    public void Configure(EntityTypeBuilder<AccountingDocument> builder)
    {
        builder.ToTable("accounting_documents", table =>
        {
            table.HasCheckConstraint("ck_accounting_documents_title", "title ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_accounting_documents_year", "year >= 2000 AND year <= 2100");
            table.HasCheckConstraint("ck_accounting_documents_no_self_parent", "parent_document_id IS NULL OR parent_document_id <> id");
        });

        builder.Property(x => x.Title).HasMaxLength(250).IsRequired();
        builder.Property(x => x.PeriodLabel).HasMaxLength(100);
        builder.Property(x => x.DocumentDate).HasColumnType("date").IsRequired();
        builder.Property(x => x.Status).HasDefaultValue(AccountingDocumentStatus.RECONCILING).IsRequired();
        builder.Property(x => x.AllowAiRead).HasDefaultValue(true).IsRequired();

        builder.HasOne(x => x.ParentDocument)
            .WithMany(x => x.Children)
            .HasForeignKey(x => x.ParentDocumentId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => x.ParentDocumentId);

        builder.HasOne(x => x.Category)
            .WithMany(x => x.Documents)
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.FileAttachment)
            .WithMany()
            .HasForeignKey(x => x.FileAttachmentId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(x => x.FileAttachmentId).IsUnique();
        builder.HasIndex(x => new { x.Year, x.CategoryId, x.DocumentDate });
    }
}
