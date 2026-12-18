using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("products", table =>
        {
            table.HasCheckConstraint("ck_products_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_products_status", "status ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_products_initial_cost",
                "(initial_cost IS NULL OR (initial_cost >= 0 AND initial_cost <> 'NaN'::numeric AND initial_cost_date IS NOT NULL))");
            table.HasCheckConstraint(
                "ck_products_initial_cost_date",
                "initial_cost_date IS NULL OR isfinite(initial_cost_date)");
        });

        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.PricingModel).HasMaxLength(100);
        builder.Property(e => e.DemoUrl).HasMaxLength(2048);
        builder.Property(e => e.InitialCost).HasPrecision(19, 2);
        builder.Property(e => e.InitialCostDate).HasColumnType("date");
        builder.Property(e => e.InitialCostNote).HasMaxLength(1000);
        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.LogoFileId);

        builder.HasOne(e => e.OwnerUser)
            .WithMany()
            .HasForeignKey(e => e.OwnerUserId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.LogoFile)
            .WithMany()
            .HasForeignKey(e => e.LogoFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
