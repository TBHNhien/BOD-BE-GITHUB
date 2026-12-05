using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProductAiUsageConfiguration : IEntityTypeConfiguration<ProductAiUsage>
{
    public void Configure(EntityTypeBuilder<ProductAiUsage> builder)
    {
        builder.ToTable("product_ai_usages", table =>
        {
            table.HasCheckConstraint("ck_product_ai_usages_task_name", "task_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_product_ai_usages_counts", "request_count >= 0 AND error_count >= 0");
            table.HasCheckConstraint(
                "ck_product_ai_usages_tokens",
                "input_tokens >= 0 AND cached_input_tokens >= 0 AND output_tokens >= 0");
            table.HasCheckConstraint(
                "ck_product_ai_usages_tier_costs",
                "input_cost >= 0 AND input_cost <> 'NaN'::numeric AND cached_input_cost >= 0 AND cached_input_cost <> 'NaN'::numeric AND output_cost >= 0 AND output_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_product_ai_usages_cost", "cost >= 0 AND cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_product_ai_usages_currency", "currency ~ '^[A-Z]{3}$'");
        });

        builder.Property(e => e.TaskName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.RequestCount).HasDefaultValue(0);
        builder.Property(e => e.ErrorCount).HasDefaultValue(0);
        builder.Property(e => e.InputTokens).HasDefaultValue(0L);
        builder.Property(e => e.CachedInputTokens).HasDefaultValue(0L);
        builder.Property(e => e.OutputTokens).HasDefaultValue(0L);
        builder.Property(e => e.InputCost).HasPrecision(19, 6).HasDefaultValue(0m);
        builder.Property(e => e.CachedInputCost).HasPrecision(19, 6).HasDefaultValue(0m);
        builder.Property(e => e.OutputCost).HasPrecision(19, 6).HasDefaultValue(0m);
        builder.Property(e => e.Cost).HasPrecision(19, 6).HasDefaultValue(0m);
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("USD");
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasIndex(e => new { e.ProductAiModelId, e.UsageDate, e.TaskName })
            .IsUnique();

        builder.HasIndex(e => e.UsageDate);

        builder.HasOne(e => e.ProductAiModel)
            .WithMany(e => e.Usages)
            .HasForeignKey(e => e.ProductAiModelId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
