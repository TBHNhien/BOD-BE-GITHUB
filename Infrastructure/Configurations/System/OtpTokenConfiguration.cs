using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class OtpTokenConfiguration : IEntityTypeConfiguration<OtpToken>
{
    public void Configure(EntityTypeBuilder<OtpToken> builder)
    {
        builder.HasOne(e => e.VerifyAccount)
            .WithMany(e => e.OtpTokens)
            .HasForeignKey(e => e.VerifyAccountId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(e => e.LastModifier)
            .WithMany()
            .HasForeignKey(e => e.LastModifierId)
            .OnDelete(DeleteBehavior.ClientSetNull);
    }
}