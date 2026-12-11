using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AiChatExchangeImageConfiguration : IEntityTypeConfiguration<AiChatExchangeImage>
{
    public void Configure(EntityTypeBuilder<AiChatExchangeImage> builder)
    {
        builder.ToTable("ai_chat_exchange_images");
        builder.Property(x => x.FileName).HasMaxLength(255).IsRequired();
        builder.Property(x => x.FilePath).HasMaxLength(500).IsRequired();
        builder.Property(x => x.ContentType).HasMaxLength(100).IsRequired();

        builder.HasIndex(x => new { x.ExchangeId, x.SortOrder }).IsUnique();
        builder.HasOne(x => x.Exchange)
            .WithMany(x => x.Images)
            .HasForeignKey(x => x.ExchangeId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
