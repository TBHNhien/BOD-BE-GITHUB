using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectPhaseConfiguration : IEntityTypeConfiguration<ProjectPhase>
{
    public void Configure(EntityTypeBuilder<ProjectPhase> builder)
    {
        builder.HasAlternateKey(e => new { e.ProjectId, e.Id });
        builder.Property(e => e.Id).UseIdentityByDefaultColumn();
        builder.Property(e => e.BlockerSummary).HasMaxLength(2000);
        builder.Property(e => e.NextAction).HasMaxLength(2000);
        builder.HasOne<Domain.Entities.System.ApplicationUser>().WithMany().HasForeignKey(e => e.OwnerUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Entities.System.ApplicationUser>().WithMany().HasForeignKey(e => e.SituationUpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.ToTable("project_phases", table =>
        {
            table.HasCheckConstraint("ck_project_phases_regular_phase", "NOT is_general_finance");
            table.HasCheckConstraint("ck_project_phases_code_name", "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_project_phases_status",
                "status IN ('PLANNED', 'IN_PROGRESS', 'PENDING_ACCEPTANCE', 'ACCEPTED', 'ON_HOLD', 'CANCELLED', 'NOT_ACCEPTED', 'UAT', 'PARTIALLY_ACCEPTED')");
            table.HasCheckConstraint("ck_project_phases_values", "(allocated_value IS NULL OR (allocated_value >= 0 AND allocated_value <> 'NaN'::numeric)) AND (tax_amount IS NULL OR (tax_amount >= 0 AND tax_amount <> 'NaN'::numeric)) AND (expected_payment_amount IS NULL OR (expected_payment_amount >= 0 AND expected_payment_amount <> 'NaN'::numeric)) AND (planned_progress_percent IS NULL OR planned_progress_percent BETWEEN 0 AND 100)");
            table.HasCheckConstraint("ck_project_phases_sequence", "sequence > 0");
            table.HasCheckConstraint("ck_project_phases_progress_percent", "progress_percent BETWEEN 0 AND 100");
            table.HasCheckConstraint("ck_project_phases_planned_dates", "planned_start_date <= planned_end_date");
            table.HasCheckConstraint("ck_project_phases_actual_dates", "actual_start_date <= actual_end_date");
        });

        builder.Property(e => e.UsesReceiptFinance).HasDefaultValue(false);
        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(200).IsRequired();
        builder.Property(e => e.Description).HasMaxLength(2000);
        builder.Property(e => e.Status).HasMaxLength(50).IsRequired();
        builder.Property(e => e.PaymentStatus).HasConversion<string>().HasMaxLength(50);
        builder.Property(e => e.ProgressPercent).HasPrecision(5, 2);
        builder.Property(e => e.AllocatedValue).HasPrecision(19, 2);
        builder.Property(e => e.TaxAmount).HasPrecision(19, 2);
        builder.Property(e => e.ExpectedPaymentAmount).HasPrecision(19, 2);
        builder.Property(e => e.ExpectedPaymentCondition).HasMaxLength(2000);
        builder.Property(e => e.PlannedProgressPercent).HasPrecision(5, 2);
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasIndex(e => new { e.ProjectId, e.Code }).IsUnique();
        builder.HasIndex(e => new { e.ProjectId, e.Sequence }).IsUnique();

        builder.HasOne(e => e.Project)
            .WithMany(e => e.Phases)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
