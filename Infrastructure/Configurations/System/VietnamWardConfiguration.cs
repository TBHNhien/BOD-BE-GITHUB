using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class VietnamWardConfiguration : IEntityTypeConfiguration<VietnamWard>
{
    public void Configure(EntityTypeBuilder<VietnamWard> builder)
    {
        builder.Property(x => x.NameSearchNormalized)
            .HasColumnName("name_search_normalized")
            .HasMaxLength(500)
            .IsRequired();

        builder.HasIndex(x => x.NameSearchNormalized);

        builder.HasOne(x => x.Province)
            .WithMany(x => x.Wards)
            .HasForeignKey(x => x.ProvinceCode)
            .HasPrincipalKey(x => x.Code);
    }
}