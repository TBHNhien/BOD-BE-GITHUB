using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class CompanyExpenseConfiguration : IEntityTypeConfiguration<CompanyExpense>
{
    public void Configure(EntityTypeBuilder<CompanyExpense> builder)
    {
        builder.ToTable("company_expenses", table =>
        {
            table.HasCheckConstraint(
                "ck_company_expenses_period",
                "isfinite(period_start) AND EXTRACT(DAY FROM period_start) = 1 " +
                "AND (period_type = 'MONTH' OR (period_type = 'YEAR' AND EXTRACT(MONTH FROM period_start) = 1))");
            table.HasCheckConstraint(
                "ck_company_expenses_category",
                "category IN ('PERSONNEL', 'INFRASTRUCTURE_CLOUD', 'EQUIPMENT_IOT', 'OPERATIONS', 'OTHER')");
            table.HasCheckConstraint(
                "ck_company_expenses_amount",
                "amount >= 0 AND amount <> 'NaN'::numeric");
            table.HasCheckConstraint(
                "ck_company_expenses_other_notes",
                "category <> 'OTHER' OR amount IS NULL OR amount = 0 OR COALESCE(notes, '') ~ '[^[:space:]]'");
        });

        builder.Property(e => e.PeriodType).HasMaxLength(5).IsRequired();
        builder.Property(e => e.PeriodStart).HasColumnType("date").IsRequired();
        builder.Property(e => e.Category).HasMaxLength(32).IsRequired();
        builder.Property(e => e.Amount).HasPrecision(19, 2);
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasIndex(e => new { e.PeriodType, e.PeriodStart, e.Category })
            .IsUnique()
            .HasFilter("deleted_at IS NULL");
    }
}
