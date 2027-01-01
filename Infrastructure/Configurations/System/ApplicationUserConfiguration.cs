using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.ToTable(table => table.HasCheckConstraint(
            "ck_aspnet_users_salutation",
            "salutation IN ('Anh', 'Chi', 'Ong', 'Ba')"));

        // Allow identifiers to be reused after soft deletion; account conflicts
        // are checked against non-deleted users by UserAccountService.
        builder.HasIndex(x => x.NormalizedUserName)
            .HasDatabaseName("UserNameIndex")
            .IsUnique(false);

        builder.Property(x => x.Cccd)
            .HasMaxLength(32)
            .HasColumnName("cccd");

        builder.Property(x => x.MaritalStatus)
            .HasColumnName("marital_status");

        builder.HasOne(x => x.Avatar)
            .WithMany()
            .HasForeignKey(x => x.AvatarId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(e => e.LastModifier)
            .WithMany()
            .HasForeignKey(e => e.LastModifierId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasOne(x => x.Manager)
            .WithMany()
            .HasForeignKey(x => x.ManagerId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
