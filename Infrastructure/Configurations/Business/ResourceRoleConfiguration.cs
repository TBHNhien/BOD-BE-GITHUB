using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ResourceRoleConfiguration : IEntityTypeConfiguration<ResourceRole>
{
    public void Configure(EntityTypeBuilder<ResourceRole> builder)
    {
        builder.ToTable("resource_roles", table =>
        {
            table.HasCheckConstraint("ck_resource_roles_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_resource_roles_default_unit_cost", "default_unit_cost >= 0 AND default_unit_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_resource_roles_sort_order", "sort_order >= 0");
        });

        builder.Property(x => x.Code).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.DefaultUnitCost).HasPrecision(19, 2).HasDefaultValue(0m);
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired().HasDefaultValue("VND");
        builder.Property(x => x.Description).HasMaxLength(500);
        builder.Property(x => x.IsActive).HasDefaultValue(true);

        builder.HasIndex(x => x.Code).IsUnique();
    }
}
