using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectEntityConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.Property(e => e.LastChangeReason).HasMaxLength(2000);
        builder.ToTable("projects", table =>
        {
            table.HasCheckConstraint("ck_projects_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_projects_statuses", "status ~ '[^[:space:]]' AND schedule_status ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_projects_progress_percent", "progress_percent BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_projects_resources", "resource_dev >= 0 AND resource_ba >= 0 AND resource_qa >= 0 AND resource_implementation >= 0 AND resource_support_ops >= 0 AND resource_pmo >= 0");
            table.HasCheckConstraint(
                "ck_projects_resource_costs",
                "(resource_dev_cost IS NULL OR (resource_dev_cost >= 0 AND resource_dev_cost <> 'NaN'::numeric)) AND " +
                "(resource_ba_cost IS NULL OR (resource_ba_cost >= 0 AND resource_ba_cost <> 'NaN'::numeric)) AND " +
                "(resource_qa_cost IS NULL OR (resource_qa_cost >= 0 AND resource_qa_cost <> 'NaN'::numeric)) AND " +
                "(resource_implementation_cost IS NULL OR (resource_implementation_cost >= 0 AND resource_implementation_cost <> 'NaN'::numeric)) AND " +
                "(resource_support_ops_cost IS NULL OR (resource_support_ops_cost >= 0 AND resource_support_ops_cost <> 'NaN'::numeric)) AND " +
                "(resource_pmo_cost IS NULL OR (resource_pmo_cost >= 0 AND resource_pmo_cost <> 'NaN'::numeric))");
            table.HasCheckConstraint("ck_projects_commission_amount", "commission_amount >= 0 AND commission_amount <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_projects_commission_percent", "commission_percent BETWEEN 0 AND 100 AND commission_percent <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_projects_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("ck_projects_headcount", "headcount >= 0");
            table.HasCheckConstraint("ck_projects_estimated_man_months",
                "estimated_man_months >= 0 AND estimated_man_months <> 'NaN'::numeric");
        });

        builder.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("VND");
        builder.Property(e => e.ReceiptsIncludeVat).HasDefaultValue(true);
        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.CustomerRepresentativeName).HasMaxLength(200);
        builder.Property(e => e.ArchitectureType).HasMaxLength(100).IsRequired();
        builder.Property(e => e.TechnologyStack).HasMaxLength(1000).IsRequired();
        builder.Property(e => e.Objective).HasMaxLength(2000).IsRequired();
        builder.Property(e => e.BusinessValue).HasMaxLength(2000).IsRequired();
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ScheduleStatus).HasMaxLength(50).IsRequired();
        builder.Property(e => e.EstimatedManMonths).HasPrecision(12, 2);
        builder.Property(e => e.CommissionAmount).HasPrecision(19, 2);
        builder.Property(e => e.CommissionPercent).HasPrecision(5, 2);
        builder.Property(e => e.ProgressPercent).HasPrecision(5, 2);
        builder.Property(e => e.ResourceDevCost).HasPrecision(19, 2);
        builder.Property(e => e.ResourceBaCost).HasPrecision(19, 2);
        builder.Property(e => e.ResourceQaCost).HasPrecision(19, 2);
        builder.Property(e => e.ResourceImplementationCost).HasPrecision(19, 2);
        builder.Property(e => e.ResourceSupportOpsCost).HasPrecision(19, 2);
        builder.Property(e => e.ResourcePmoCost).HasPrecision(19, 2);
        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.CustomerPartnerId);
        builder.HasIndex(e => e.LogoFileId);

        builder.HasOne(e => e.ManagerUser)
            .WithMany()
            .HasForeignKey(e => e.ManagerUserId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.CustomerPartner)
            .WithMany()
            .HasForeignKey(e => e.CustomerPartnerId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.LogoFile)
            .WithMany()
            .HasForeignKey(e => e.LogoFileId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
