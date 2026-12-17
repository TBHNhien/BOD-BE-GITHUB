using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasReceiptConfiguration : IEntityTypeConfiguration<SaasReceipt>
{
    public void Configure(EntityTypeBuilder<SaasReceipt> builder)
    {
        builder.ToTable("saas_receipts", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_receipts_amount",
                "amount > 0 AND amount <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_saas_receipts_received_date",
                "isfinite(received_date)");
        });

        builder.Property(e => e.ReceivedDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.Amount).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.Reference).HasMaxLength(100);
        builder.Property(e => e.Notes).HasMaxLength(1000);
        builder.Property(e => e.IsVoided).HasDefaultValue(false).IsRequired();
        builder.Property(e => e.VoidReason).HasMaxLength(500);

        builder.HasOne(e => e.PaymentSchedule)
            .WithMany(s => s.Receipts)
            .HasForeignKey(e => e.PaymentScheduleId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.PaymentScheduleId);
        builder.HasIndex(e => e.ReceivedDate);
        builder.HasIndex(e => e.IsVoided);
    }
}
