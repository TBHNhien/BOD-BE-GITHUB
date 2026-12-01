using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CrmOpportunityStageHistoryConfiguration : IEntityTypeConfiguration<CrmOpportunityStageHistory>
{
    public void Configure(EntityTypeBuilder<CrmOpportunityStageHistory> builder)
    {
        builder.ToTable("crm_opportunity_stage_histories", table =>
        {
            table.HasCheckConstraint(
                "ck_crm_opportunity_stage_histories_expected_value_non_negative",
                "expected_value >= 0");
            table.HasCheckConstraint(
                "ck_crm_opportunity_stage_histories_probability_range",
                "probability BETWEEN 0 AND 100");
        });

        builder.Property(e => e.FromStage).HasMaxLength(50);
        builder.Property(e => e.ToStage).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ExpectedValue).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.Probability).IsRequired();
        builder.Property(e => e.ChangedAt).HasDefaultValueSql("CURRENT_TIMESTAMP").IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasIndex(e => new { e.OpportunityId, e.ChangedAt }).IsDescending(false, true);

        builder.HasOne(e => e.Opportunity)
            .WithMany(o => o.StageHistories)
            .HasForeignKey(e => e.OpportunityId)
            .IsRequired(false)
            .OnDelete(DeleteBehavior.ClientNoAction);

        builder.HasOne(e => e.ChangedByUser)
            .WithMany()
            .HasForeignKey(e => e.ChangedByUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
