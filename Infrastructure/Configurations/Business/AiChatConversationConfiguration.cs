using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AiChatConversationConfiguration : IEntityTypeConfiguration<AiChatConversation>
{
    public void Configure(EntityTypeBuilder<AiChatConversation> builder)
    {
        builder.ToTable("ai_chat_conversations");
        builder.Property(x => x.ExternalThreadId).HasMaxLength(128);
        builder.Property(x => x.InstructionsHash).HasMaxLength(64);
        builder.Property(x => x.Title).HasMaxLength(AiChatConversation.MaxTitleLength).IsRequired();

        builder.HasIndex(x => x.PublicId).IsUnique();
        builder.HasIndex(x => new { x.UserId, x.LastMessageAt });
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
