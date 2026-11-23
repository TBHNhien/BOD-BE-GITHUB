using Application.Common.Constants;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.Property(e => e.IpAddress)
            .HasMaxLength(AuditLogConstants.MaxIpAddressLength);

        builder.Property(e => e.UserAgent)
            .HasMaxLength(AuditLogConstants.MaxUserAgentLength);

        builder.HasOne(e => e.Creator)
            .WithMany()
            .HasForeignKey(e => e.CreatorId)
            .OnDelete(DeleteBehavior.ClientSetNull);

        builder.HasIndex(e => e.CreatedAt)
            .IsDescending();

        builder.HasIndex(e => e.ChangeSetId);

        builder.HasIndex(e => new { e.EntityTable, e.EntityId, e.CreatedAt })
            .IsDescending(false, false, true);

        builder.HasIndex(e => new { e.Action, e.CreatedAt })
            .IsDescending(false, true);
    }
}
