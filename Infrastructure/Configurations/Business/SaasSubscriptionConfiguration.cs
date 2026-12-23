using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasSubscriptionConfiguration : IEntityTypeConfiguration<SaasSubscription>
{
    public void Configure(EntityTypeBuilder<SaasSubscription> builder)
    {
        builder.ToTable("saas_subscriptions", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_subscriptions_names",
                "product_name ~ '[^[:space:]]' AND customer_name ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_saas_subscriptions_mrr", "mrr >= 0 AND mrr <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_saas_subscriptions_list_price", "list_price >= 0 AND list_price <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_saas_subscriptions_commission_amount", "commission_amount >= 0 AND commission_amount <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_saas_subscriptions_account_count", "account_count IS NULL OR account_count >= 1");
            table.HasCheckConstraint(
                "ck_saas_subscriptions_billing_cycle",
                "billing_cycle IN ('MONTHLY','QUARTERLY','YEARLY','ONE_TIME')");
            table.HasCheckConstraint(
                "ck_saas_subscriptions_status",
                "status IN ('NEW','ACTIVE','RENEWED','INACTIVE','CANCELED')");
            table.HasCheckConstraint(
                "ck_saas_subscriptions_dates",
                "isfinite(start_date) AND (end_date IS NULL OR (isfinite(end_date) AND end_date >= start_date)) " +
                "AND (renewed_at IS NULL OR (isfinite(renewed_at) AND renewed_at >= start_date))");
        });

        builder.Property(e => e.ProductName).HasMaxLength(255).IsRequired();
        builder.Property(e => e.CustomerName).HasMaxLength(255).IsRequired();
        builder.Property(e => e.PlanTier).HasMaxLength(12);
        builder.Property(e => e.BillingCycle).HasMaxLength(20);
        builder.Property(e => e.ListPrice).HasPrecision(19, 2);
        builder.Property(e => e.Mrr).HasPrecision(19, 2);
        builder.Property(e => e.CommissionAmount).HasPrecision(19, 2);
        builder.Property(e => e.StartDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.EndDate).HasColumnType("date");
        builder.Property(e => e.Status).HasMaxLength(20).IsRequired();
        builder.Property(e => e.RenewedAt).HasColumnType("date");
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasOne(e => e.Project).WithMany(p => p.SaasSubscriptions)
            .HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Partner).WithMany(p => p.SaasSubscriptions)
            .HasForeignKey(e => e.PartnerId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.Product).WithMany(p => p.SaasSubscriptions)
            .HasForeignKey(e => e.ProductId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(e => e.SaasCategory).WithMany(c => c.Subscriptions)
            .HasForeignKey(e => new { e.SaasCategoryId, e.ProductId })
            .HasPrincipalKey(c => new { c.Id, c.ProductId })
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.ProjectId);
        builder.HasIndex(e => e.PartnerId);
        builder.HasIndex(e => e.ProductId);
        builder.HasIndex(e => e.SaasCategoryId);
        builder.HasIndex(e => e.Status);
        builder.HasIndex(e => e.StartDate);
    }
}
