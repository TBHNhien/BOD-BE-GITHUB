using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CrmOpportunityConfiguration : IEntityTypeConfiguration<CrmOpportunity>
{
    public void Configure(EntityTypeBuilder<CrmOpportunity> builder)
    {
        builder.ToTable("crm_opportunities", table =>
        {
            table.HasCheckConstraint(
                "ck_crm_opportunities_code_name",
                "code ~ '[^[:space:]]' AND name ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_crm_opportunities_expected_value_non_negative",
                "expected_value >= 0");
            table.HasCheckConstraint(
                "ck_crm_opportunities_probability_range",
                "probability BETWEEN 0 AND 100");
            table.HasCheckConstraint(
                "ck_crm_opportunities_cost_non_negative",
                "cost IS NULL OR (cost >= 0 AND cost <> 'NaN'::numeric)");
        });

        builder.Property(e => e.Code).HasMaxLength(100).IsRequired();
        builder.Property(e => e.Name).HasMaxLength(250).IsRequired();
        builder.Property(e => e.OpportunityType).HasMaxLength(50).IsRequired();
        builder.Property(e => e.Stage).HasMaxLength(50).IsRequired();
        builder.Property(e => e.ExpectedValue).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.Probability).IsRequired();
        builder.Property(e => e.ExpectedCloseDate).HasColumnType("date");
        builder.Property(e => e.ClosedAt).HasColumnType("date");
        builder.Property(e => e.LostReason).HasMaxLength(1000);
        builder.Property(e => e.NeedDescription).HasMaxLength(50);
        builder.Property(e => e.Cost).HasPrecision(19, 2);
        builder.Property(e => e.CostNote).HasMaxLength(1000);
        builder.Property(e => e.Notes).HasMaxLength(4000);

        builder.HasIndex(e => e.Code).IsUnique();
        builder.HasIndex(e => e.Stage);
        builder.HasIndex(e => e.OpportunityType);
        builder.HasIndex(e => e.LeadId);
        builder.HasIndex(e => e.PartnerId);
        builder.HasIndex(e => e.OwnerUserId);
        builder.HasIndex(e => e.ExpectedCloseDate);
        builder.HasIndex(e => e.ClosedAt);
        builder.HasIndex(e => e.ProjectId)
            .IsUnique()
            .HasFilter("project_id IS NOT NULL AND deleted_at IS NULL");
        builder.HasIndex(e => e.SaasSubscriptionId);
        builder.HasIndex(e => e.NeedDescription);

        builder.HasOne(e => e.Lead)
            .WithMany(l => l.Opportunities)
            .HasForeignKey(e => e.LeadId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Partner)
            .WithMany(p => p.Opportunities)
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Project)
            .WithMany()
            .HasForeignKey(e => e.ProjectId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.SaasSubscription)
            .WithMany()
            .HasForeignKey(e => e.SaasSubscriptionId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.OwnerUser)
            .WithMany()
            .HasForeignKey(e => e.OwnerUserId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
