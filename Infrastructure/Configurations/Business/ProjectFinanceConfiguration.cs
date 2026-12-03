using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectFinanceConfiguration : IEntityTypeConfiguration<ProjectFinance>
{
    public void Configure(EntityTypeBuilder<ProjectFinance> builder)
    {
        builder.ToTable("project_finances", table =>
        {
            table.HasCheckConstraint("ck_project_finances_contract_revenue",
                "contract_revenue >= 0 AND contract_revenue <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_budget_cost",
                "budget_cost >= 0 AND budget_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_actual_cost_cumulative",
                "actual_cost_cumulative >= 0 AND actual_cost_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_estimated_remaining_cost",
                "estimated_remaining_cost >= 0 AND estimated_remaining_cost <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_forecast_pn_l", "forecast_pn_l <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_currency", "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint("ck_project_finances_accepted_amount_cumulative",
                "accepted_amount_cumulative >= 0 AND accepted_amount_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_recognized_revenue_cumulative",
                "recognized_revenue_cumulative >= 0 AND recognized_revenue_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_received_amount_cumulative",
                "received_amount_cumulative >= 0 AND received_amount_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_paid_cost_cumulative",
                "paid_cost_cumulative >= 0 AND paid_cost_cumulative <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_project_finances_snapshot_source",
                "snapshot_source IN ('LEGACY_MANUAL', 'PHASE_ROLLUP')");
            table.HasCheckConstraint("ck_project_finances_manual_required_costs",
                "snapshot_source <> 'LEGACY_MANUAL' OR (budget_cost IS NOT NULL AND actual_cost_cumulative IS NOT NULL)");
        });

        builder.Property(e => e.ContractRevenue).HasPrecision(19, 2);
        builder.Property(e => e.BudgetCost).HasPrecision(19, 2);
        builder.Property(e => e.ActualCostCumulative).HasPrecision(19, 2);
        builder.Property(e => e.EstimatedRemainingCost).HasPrecision(19, 2);
        builder.Property(e => e.ForecastPnL).HasPrecision(20, 2);
        builder.Property(e => e.AcceptedAmountCumulative).HasPrecision(19, 2);
        builder.Property(e => e.RecognizedRevenueCumulative).HasPrecision(19, 2);
        builder.Property(e => e.ReceivedAmountCumulative).HasPrecision(19, 2);
        builder.Property(e => e.PaidCostCumulative).HasPrecision(19, 2);
        builder.Property(e => e.SnapshotSource).HasDefaultValue(ProjectFinanceSnapshotSource.LEGACY_MANUAL);
        builder.Property(e => e.Currency).HasMaxLength(3).IsRequired().HasDefaultValue("VND");
        builder.Property(e => e.Notes).HasMaxLength(2000);
        builder.HasOne<ProjectAcceptance>().WithMany().HasForeignKey(e => new { e.ProjectId, e.SourceAcceptanceId })
            .HasPrincipalKey(e => new { e.ProjectId, e.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<ProjectContractAddendum>().WithMany().HasForeignKey(e => new { e.ProjectId, e.SourceAddendumId })
            .HasPrincipalKey(e => new { e.ProjectId, e.Id }).OnDelete(DeleteBehavior.Restrict);
        builder.Property(e => e.RecordedAt).HasDefaultValueSql("CURRENT_TIMESTAMP");
        builder.HasIndex(e => new { e.ProjectId, e.RecordedAt, e.Id }).IsDescending(false, true, true);

        builder.HasOne(e => e.Project)
            .WithMany(e => e.Finances)
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.CreatedByUser)
            .WithMany()
            .HasForeignKey(e => e.CreatedByUserId)
            .OnDelete(DeleteBehavior.ClientNoAction);
    }
}
