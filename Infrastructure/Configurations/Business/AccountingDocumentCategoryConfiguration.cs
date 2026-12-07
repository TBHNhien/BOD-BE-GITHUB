using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AccountingDocumentCategoryConfiguration : IEntityTypeConfiguration<AccountingDocumentCategory>
{
    public void Configure(EntityTypeBuilder<AccountingDocumentCategory> builder)
    {
        builder.ToTable("accounting_document_categories", table =>
        {
            table.HasCheckConstraint("ck_accounting_document_categories_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_accounting_document_categories_sort_order", "sort_order >= 0");
        });

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);
        builder.HasIndex(x => x.Code).IsUnique();
    }
}
