using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductAiModelConfiguration : IEntityTypeConfiguration<ProductAiModel>
{
    public void Configure(EntityTypeBuilder<ProductAiModel> builder)
    {
        builder.ToTable("product_ai_models", table =>
        {
            table.HasCheckConstraint(
                "ck_product_ai_models_required_text",
                "name ~ '[^[:space:]]' AND provider ~ '[^[:space:]]' AND model_name ~ '[^[:space:]]' AND status ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_product_ai_models_external_key",
                "external_key IS NULL OR external_key ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_product_ai_models_input_price",
                "input_price_per_million IS NULL OR (input_price_per_million >= 0 AND input_price_per_million <> 'NaN'::numeric)");
            table.HasCheckConstraint(
                "ck_product_ai_models_cached_input_price",
                "cached_input_price_per_million IS NULL OR (cached_input_price_per_million >= 0 AND cached_input_price_per_million <> 'NaN'::numeric)");
            table.HasCheckConstraint(
                "ck_product_ai_models_output_price",
                "output_price_per_million IS NULL OR (output_price_per_million >= 0 AND output_price_per_million <> 'NaN'::numeric)");
            table.HasCheckConstraint(
                "ck_product_ai_models_currency",
                "currency ~ '^[A-Z]{3}$'");
        });

        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Provider).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ModelName).HasMaxLength(150).IsRequired();
        builder.Property(e => e.ExternalKey).HasMaxLength(150);
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.InputPricePerMillion).HasPrecision(19, 6);
        builder.Property(e => e.CachedInputPricePerMillion).HasPrecision(19, 6);
        builder.Property(e => e.OutputPricePerMillion).HasPrecision(19, 6);
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("USD");
        builder.Property(e => e.ExtraSettings).HasColumnType("jsonb");

        builder.HasIndex(e => new { e.ProductId, e.Provider, e.ModelName })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");

        builder.HasIndex(e => e.ExternalKey)
            .IsUnique()
            .HasFilter("external_key IS NOT NULL AND deleted_at IS NULL");

        builder.HasIndex(e => new { e.ProductId, e.Status });

        builder.HasOne(e => e.Product)
            .WithMany(e => e.AiModels)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
