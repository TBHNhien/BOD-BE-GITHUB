using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductPartnerConfiguration : IEntityTypeConfiguration<ProductPartner>
{
    public void Configure(EntityTypeBuilder<ProductPartner> builder)
    {
        builder.ToTable("product_partners", table =>
            table.HasCheckConstraint("ck_product_partners_relation_type", "relation_type ~ '[^[:space:]]'"));

        builder.HasKey(e => new { e.ProductId, e.PartnerId, e.RelationType });
        builder.Property(e => e.RelationType).HasMaxLength(50);
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.CreatedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.HasIndex(e => e.PartnerId);

        builder.HasOne(e => e.Product)
            .WithMany(e => e.ProductPartners)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.Partner)
            .WithMany(e => e.ProductPartners)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
