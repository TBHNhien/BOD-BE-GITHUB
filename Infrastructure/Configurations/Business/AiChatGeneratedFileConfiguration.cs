using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AiChatGeneratedFileConfiguration : IEntityTypeConfiguration<AiChatGeneratedFile>
{
    public void Configure(EntityTypeBuilder<AiChatGeneratedFile> builder)
    {
        builder.ToTable("ai_chat_generated_files");
        builder.Property(x => x.AttachmentId).HasMaxLength(64).IsRequired();
        builder.Property(x => x.FileName).HasMaxLength(255);

        builder.HasIndex(x => x.AttachmentId).IsUnique();
        builder.HasIndex(x => x.UserId);
        builder.HasOne<ApplicationUser>()
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
