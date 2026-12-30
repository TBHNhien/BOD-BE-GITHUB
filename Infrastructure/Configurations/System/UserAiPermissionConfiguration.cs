using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class UserAiPermissionConfiguration : IEntityTypeConfiguration<UserAiPermission>
{
    public void Configure(EntityTypeBuilder<UserAiPermission> builder)
    {
        builder.Property(x => x.PermissionCode)
            .HasMaxLength(100)
            .IsRequired();

        builder.HasIndex(x => new { x.UserId, x.PermissionCode })
            .IsUnique();

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
