using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectPhaseFinanceConfiguration : IEntityTypeConfiguration<ProjectPhaseFinance>
{
    public void Configure(EntityTypeBuilder<ProjectPhaseFinance> builder)
    {
        builder.ToTable("project_phase_finances", table =>
        {
            table.HasCheckConstraint("ck_project_phase_finances_allocated_value",
                "allocated_value >= 0 AND allocated_value <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_budget_cost",
                "budget_cost >= 0 AND budget_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_actual_cost_cumulative",
                "actual_cost_cumulative >= 0 AND actual_cost_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_estimated_remaining_cost",
                "estimated_remaining_cost >= 0 AND estimated_remaining_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_accepted_amount_cumulative",
                "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_recognized_revenue_cumulative",
                "recognized_revenue_cumulative >= 0 AND recognized_revenue_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_received_amount_cumulative",
                "received_amount_cumulative >= 0 AND received_amount_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_paid_cost_cumulative",
                "paid_cost_cumulative >= 0 AND paid_cost_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_phase_finances_expected_payment_amount",
                "expected_payment_amount >= 0 AND expected_payment_amount <> 'NaN'::numeric");
            table.HasTrigger("project_phase_finances_append_only");
        });

        builder.Property(e => e.AllocatedValue).HasPrecision(19, 2);
        builder.Property(e => e.BudgetCost).HasPrecision(19, 2);
        builder.Property(e => e.ActualCostCumulative).HasPrecision(19, 2);
        builder.Property(e => e.EstimatedRemainingCost).HasPrecision(19, 2);
        builder.Property(e => e.AcceptedAmountCumulative).HasPrecision(19, 2);
        builder.Property(e => e.RecognizedRevenueCumulative).HasPrecision(19, 2);
        builder.Property(e => e.ReceivedAmountCumulative).HasPrecision(19, 2);
        builder.Property(e => e.PaidCostCumulative).HasPrecision(19, 2);
        builder.Property(e => e.ExpectedPaymentAmount).HasPrecision(19, 2);
        builder.Property(e => e.RecordedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.Property(e => e.Currency).HasMaxLength(3);
        builder.Property(e => e.ExpectedPaymentCondition).HasMaxLength(2000);
        builder.HasOne<ProjectAcceptance>().WithMany().HasForeignKey(e => new { e.ProjectId, e.SourceAcceptanceId })
            .HasPrincipalKey(e => new { e.ProjectId, e.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectContractAddendum>().WithMany().HasForeignKey(e => new { e.ProjectId, e.SourceAddendumId })
            .HasPrincipalKey(e => new { e.ProjectId, e.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<Domain.Entities.System.ApplicationUser>().WithMany().HasForeignKey(e => e.LastManualUpdatedByUserId).OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(e => new { e.PhaseId, e.RecordedAt, e.Id }).IsDescending(false, true, true);

        builder.HasOne(e => e.Phase)
            .WithMany(e => e.Finances)
            .HasForeignKey(e => new { e.ProjectId, e.PhaseId })
            .HasPrincipalKey(e => new { e.ProjectId, e.Id })
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
