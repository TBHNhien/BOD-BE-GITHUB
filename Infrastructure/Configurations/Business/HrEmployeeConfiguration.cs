using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class HrEmployeeConfiguration : IEntityTypeConfiguration<HrEmployee>
{
    public void Configure(EntityTypeBuilder<HrEmployee> builder)
    {
        builder.ToTable("hr_employees", table =>
        {
            table.HasCheckConstraint(
                "ck_hr_employees_source_external_id",
                "external_source ~ '[^[:space:]]' AND external_id ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_hr_employees_code_name",
                "employee_code ~ '[^[:space:]]' AND full_name ~ '[^[:space:]]'");
        });

        builder.Property(e => e.ExternalSource).HasMaxLength(100).IsRequired();
        builder.Property(e => e.ExternalId).HasMaxLength(100).IsRequired();
        builder.Property(e => e.EmployeeCode).HasMaxLength(100).IsRequired();
        builder.Property(e => e.FullName).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Email).HasMaxLength(254);
        builder.Property(e => e.Phone).HasMaxLength(50);
        builder.Property(e => e.DepartmentExternalId).HasMaxLength(100);
        builder.Property(e => e.DepartmentCode).HasMaxLength(100);
        builder.Property(e => e.DepartmentName).HasMaxLength(200);
        builder.Property(e => e.ManagerExternalEmployeeId).HasMaxLength(100);
        builder.Property(e => e.JobTitle).HasMaxLength(200);
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.JoinDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.ResignDate).HasColumnType("date");
        builder.Property(e => e.IsDeletedAtSource).IsRequired();
        builder.Property(e => e.SourceUpdatedAt).IsRequired();
        builder.Property(e => e.LastSyncedAt).IsRequired();

        builder.HasOne(e => e.Department)
            .WithMany(d => d.Employees)
            .HasForeignKey(e => e.DepartmentId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => new { e.ExternalSource, e.ExternalId }).IsUnique();
        builder.HasIndex(e => e.EmployeeCode);
        builder.HasIndex(e => e.DepartmentId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.JoinDate);
        builder.HasIndex(e => e.ResignDate);
        builder.HasIndex(e => e.ManagerExternalEmployeeId);
    }
}
