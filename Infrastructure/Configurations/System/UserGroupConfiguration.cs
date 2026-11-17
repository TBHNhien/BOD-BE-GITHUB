using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class UserGroupConfiguration : IEntityTypeConfiguration<UserGroup>
{
    public void Configure(EntityTypeBuilder<UserGroup> builder)
    {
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