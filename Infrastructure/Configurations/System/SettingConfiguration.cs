using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class SettingConfiguration : IEntityTypeConfiguration<Setting>
{
    public void Configure(EntityTypeBuilder<Setting> builder)
    {
        builder.HasOne(x => x.Logo)
            .WithMany()
            .HasForeignKey(x => x.LogoId)
            .OnDelete(DeleteBehavior.SetNull);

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