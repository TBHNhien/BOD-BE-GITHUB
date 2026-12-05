using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductIndustryConfiguration : IEntityTypeConfiguration<ProductIndustry>
{
    public void Configure(EntityTypeBuilder<ProductIndustry> builder)
    {
        builder.ToTable("product_industries");
        builder.HasKey(e => new { e.ProductId, e.IndustryId });

        builder.HasOne(e => e.Product)
            .WithMany(e => e.ProductIndustries)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Industry)
            .WithMany(e => e.ProductIndustries)
            .HasForeignKey(e => e.IndustryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
