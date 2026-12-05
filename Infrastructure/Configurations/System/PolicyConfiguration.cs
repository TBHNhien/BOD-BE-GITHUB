using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class PolicyConfiguration : IEntityTypeConfiguration<Policy>
{
    public void Configure(EntityTypeBuilder<Policy> builder)
    {
        // Code - unique
        builder.Property(p => p.Code)
            .HasMaxLength(100)
            .IsRequired();
        
        // Name
        builder.Property(p => p.Name)
            .HasMaxLength(200)
            .IsRequired();
        
        // Description
        builder.Property(p => p.Description)
            .HasMaxLength(500);
        
        // Module
        builder.Property(p => p.Module)
            .HasMaxLength(100);
        
        builder.HasIndex(p => p.Module);
    }
}