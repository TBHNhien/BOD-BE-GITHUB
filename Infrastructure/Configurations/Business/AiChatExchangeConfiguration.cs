using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AiChatExchangeConfiguration : IEntityTypeConfiguration<AiChatExchange>
{
    public void Configure(EntityTypeBuilder<AiChatExchange> builder)
    {
        builder.ToTable("ai_chat_exchanges");
        builder.Property(x => x.ExternalThreadId).HasMaxLength(128);
        builder.Property(x => x.Question).HasMaxLength(8000).IsRequired();
        builder.Property(x => x.Answer).HasColumnType("text").IsRequired();
        builder.Property(x => x.StepsJson).HasColumnType("jsonb");

        builder.HasIndex(x => new { x.UserId, x.Id });
        builder.HasIndex(x => new { x.ConversationId, x.Id });
        builder.HasOne(x => x.Conversation)
            .WithMany(x => x.Exchanges)
            .HasForeignKey(x => x.ConversationId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
