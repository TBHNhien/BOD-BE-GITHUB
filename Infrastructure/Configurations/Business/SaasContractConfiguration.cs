using Domain.Entities.Business;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasContractConfiguration : IEntityTypeConfiguration<SaasContract>
{
    public void Configure(EntityTypeBuilder<SaasContract> builder)
    {
        builder.ToTable("saas_contracts", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_contracts_value",
                "contract_value >= 0 AND contract_value <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_saas_contracts_billing_cycle",
                "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY','ONE_TIME')");
            table.HasCheckConstraint(
                "ck_saas_contracts_status",
                "status IN ('CONFIRMED','CANCELED')");
            table.HasCheckConstraint(
                "ck_saas_contracts_currency",
                "currency ~ '^[A-Z]{3}$'");
            table.HasCheckConstraint(
                "ck_saas_contracts_dates",
                "isfinite(signed_at) AND (start_date IS NULL OR isfinite(start_date)) AND " +
                "(end_date IS NULL OR (isfinite(end_date) AND (start_date IS NULL OR end_date >= start_date)))");
        });

        builder.Property(e => e.ContractValue).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.SignedAt).HasColumnType("date").IsRequired();
        builder.Property(e => e.StartDate).HasColumnType("date");
        builder.Property(e => e.EndDate).HasColumnType("date");
        builder.Property(e => e.BillingCycle).HasMaxLength(20).HasDefaultValue(SaasBillingCycle.MONTHLY).IsRequired();
        builder.Property(e => e.Currency).HasMaxLength(3).HasDefaultValue("VND").IsRequired();
        builder.Property(e => e.Status).HasMaxLength(20).HasDefaultValue(SaasContractStatus.CONFIRMED).IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasOne(e => e.Opportunity)
            .WithOne(o => o.SaasContract)
            .HasForeignKey<SaasContract>(e => e.OpportunityId)
            .OnDelete(DeleteBehavior.SetNull);

        builder.HasOne(e => e.Subscription)
            .WithMany(s => s.Contracts)
            .HasForeignKey(e => e.SubscriptionId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Product)
            .WithMany(p => p.SaasContracts)
            .HasForeignKey(e => e.ProductId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Partner)
            .WithMany()
            .HasForeignKey(e => e.PartnerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.OpportunityId)
            .IsUnique()
            .HasFilter("opportunity_id IS NOT NULL AND deleted_at IS NULL");
        builder.HasIndex(e => e.SubscriptionId);
        builder.HasIndex(e => e.ProductId);
        builder.HasIndex(e => e.PartnerId);
        builder.HasIndex(e => e.SignedAt);
        builder.HasIndex(e => e.Status);
    }
}
