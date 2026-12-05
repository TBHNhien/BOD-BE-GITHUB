using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class PaymentMilestoneConfiguration : IEntityTypeConfiguration<PaymentMilestone>
{
    public void Configure(EntityTypeBuilder<PaymentMilestone> builder)
    {
        builder.ToTable("payment_milestones", table =>
        {
            table.HasCheckConstraint(
                "ck_payment_milestones_names",
                "project_name ~ '[^[:space:]]' AND title ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_payment_milestones_amounts",
                "amount >= 0 AND amount <> 'NaN'::numeric AND paid_amount >= 0 AND paid_amount <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_payment_milestones_dates",
                "isfinite(due_date) AND (paid_date IS NULL OR isfinite(paid_date))");
            // A paid instalment always records when the money arrived.
            table.HasCheckConstraint(
                "ck_payment_milestones_paid",
                "status <> 'PAID' OR paid_date IS NOT NULL");
        });

        builder.Property(e => e.ProjectName).HasMaxLength(255).IsRequired();
        builder.Property(e => e.Title).HasMaxLength(255).IsRequired();
        builder.Property(e => e.DueDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.Amount).HasPrecision(19, 2);
        builder.Property(e => e.Status).HasMaxLength(10).IsRequired();
        builder.Property(e => e.PaidDate).HasColumnType("date");
        builder.Property(e => e.PaidAmount).HasPrecision(19, 2);
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasOne(e => e.Project).WithMany()
            .HasForeignKey(e => e.ProjectId).OnDelete(DeleteBehavior.SetNull);

        builder.HasIndex(e => e.ProjectId);
        builder.HasIndex(e => e.DueDate);
        builder.HasIndex(e => e.Status);
    }
}
