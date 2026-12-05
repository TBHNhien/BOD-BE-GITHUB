using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class ApplicationRoleConfiguration : IEntityTypeConfiguration<ApplicationRole>
{
    public void Configure(EntityTypeBuilder<ApplicationRole> builder)
    {
        builder.Property(e => e.Code).HasMaxLength(20);
        builder.Property(e => e.Description).HasMaxLength(255);
        builder.Property(e => e.NameEn).HasMaxLength(256);
        builder.Property(e => e.IsActive).HasDefaultValue(true);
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