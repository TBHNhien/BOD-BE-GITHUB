using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class SaasPaymentScheduleConfiguration : IEntityTypeConfiguration<SaasPaymentSchedule>
{
    public void Configure(EntityTypeBuilder<SaasPaymentSchedule> builder)
    {
        builder.ToTable("saas_payment_schedules", table =>
        {
            table.HasCheckConstraint(
                "ck_saas_payment_schedules_title",
                "title ~ '[^[:space:]]'");
            table.HasCheckConstraint(
                "ck_saas_payment_schedules_amount",
                "amount > 0 AND amount <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_saas_payment_schedules_dates",
                "isfinite(due_date) AND (service_from IS NULL OR isfinite(service_from)) AND " +
                "(service_to IS NULL OR (isfinite(service_to) AND (service_from IS NULL OR service_to >= service_from)))");
        });

        builder.Property(e => e.Title).HasMaxLength(250).IsRequired();
        builder.Property(e => e.ServiceFrom).HasColumnType("date");
        builder.Property(e => e.ServiceTo).HasColumnType("date");
        builder.Property(e => e.DueDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.Amount).HasPrecision(19, 2).IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(1000);

        builder.HasOne(e => e.Contract)
            .WithMany(c => c.PaymentSchedules)
            .HasForeignKey(e => e.ContractId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.ContractId);
        builder.HasIndex(e => e.DueDate);
    }
}
