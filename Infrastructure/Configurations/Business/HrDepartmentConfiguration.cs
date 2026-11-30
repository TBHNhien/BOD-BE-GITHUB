using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class HrDepartmentConfiguration : IEntityTypeConfiguration<HrDepartment>
{
    public void Configure(EntityTypeBuilder<HrDepartment> builder)
    {
        builder.ToTable("hr_departments", table =>
        {
            table.HasCheckConstraint(
                "ck_hr_departments_source_external_id",
                "external_source ~ '[^[:space:]]' AND external_id ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_hr_departments_code_name",
                "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
        });

        builder.Property(e => e.ExternalSource).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.ParentExternalId).HasMaxLength(100);
        builder.Property(e => e.ManagerExternalEmployeeId).HasMaxLength(100);
        builder.Property(e => e.IsActive).IsRequired();
        builder.Property(e => e.SourceUpdatedAt).IsRequired();
        builder.Property(e => e.LastSyncedAt).IsRequired();

        builder.HasIndex(e => new { e.ExternalSource, e.ExternalId }).IsUnique();
        builder.HasIndex(e => e.IsActive);
        builder.HasIndex(e => e.Code);
    }
}
