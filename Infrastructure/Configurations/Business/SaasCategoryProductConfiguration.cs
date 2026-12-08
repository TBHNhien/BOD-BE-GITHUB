using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasCategoryProductConfiguration : IEntityTypeConfiguration<SaasCategoryProduct>
{
    public void Configure(EntityTypeBuilder<SaasCategoryProduct> builder)
    {
        builder.ToTable("saas_category_products", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_category_products_revenue_share_percent",
                "revenue_share_percent > 0 AND revenue_share_percent <= 100 AND revenue_share_percent <> 'NaN'::numeric");
        });

        builder.HasKey(e => new { e.SaasCategoryId, e.ProductId });

        builder.Property(e => e.RevenueSharePercent).HasPrecision(5, 2);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");

        builder.HasOne(e => e.SaasCategory)
            .WithMany(c => c.CategoryProducts)
            .HasForeignKey(e => e.SaasCategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Product)
            .WithMany(p => p.SaasCategoryProducts)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.ProductId);
    }
}
