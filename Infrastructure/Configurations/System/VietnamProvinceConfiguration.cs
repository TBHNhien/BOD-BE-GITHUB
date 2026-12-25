using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.System;

public class VietnamProvinceConfiguration : IEntityTypeConfiguration<VietnamProvince>
{
    public void Configure(EntityTypeBuilder<VietnamProvince> builder)
    {
        builder.Property(x => x.NameSearchNormalized)
            .HasColumnName("name_search_normalized")
            .HasMaxLength(500)
            .IsRequired();

        builder.Property(x => x.IsDigitalTransformationFeatured)
            .HasColumnName("is_digital_transformation_featured")
            .HasDefaultValue(false)
            .IsRequired();

        builder.HasIndex(x => x.NameSearchNormalized);
    }
}
