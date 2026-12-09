using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasCategoryConfiguration : IEntityTypeConfiguration<SaasCategory>
{
    public void Configure(EntityTypeBuilder<SaasCategory> builder)
    {
        builder.ToTable("saas_categories", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_categories_code_name",
                "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_saas_categories_sort_order", "sort_order >= 0");
            table.HasCheckConstraint("ck_saas_categories_price", "price >= 0 AND price <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_saas_categories_billing_cycle",
                "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY')");
        });

        builder.Property(x => x.Code).HasMaxLength(100).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.Price).HasPrecision(19, 2);
        builder.Property(x => x.BillingCycle)
            .HasMaxLength(20)
            .HasDefaultValue(SaasBillingCycle.MONTHLY)
            .IsRequired();
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        builder.HasOne(x => x.Product)
            .WithMany(p => p.SaasCategories)
            .HasForeignKey(x => x.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        // Alternate key enabling composite FK (saas_category_id, product_id) on saas_subscriptions.
        builder.HasAlternateKey(x => new { x.Id, x.ProductId });

        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => x.ProductId);
    }
}
