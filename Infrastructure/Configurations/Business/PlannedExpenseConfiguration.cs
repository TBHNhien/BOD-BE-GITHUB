using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class PlannedExpenseConfiguration : IEntityTypeConfiguration<PlannedExpense>
{
    public void Configure(EntityTypeBuilder<PlannedExpense> builder)
    {
        builder.ToTable("planned_expenses", table =>
        {
            table.HasCheckConstraint("ck_planned_expenses_title", "title ~ '[^[:space:]]'");
            table.HasCheckConstraint("ck_planned_expenses_amount", "amount >= 0 AND amount <> 'NaN'::numeric");
            table.HasCheckConstraint("ck_planned_expenses_due_date", "isfinite(due_date)");
        });

        builder.Property(e => e.Title).HasMaxLength(255).IsRequired();
        builder.Property(e => e.DueDate).HasColumnType("date").IsRequired();
        builder.Property(e => e.Amount).HasPrecision(19, 2);
        builder.Property(e => e.ApprovalStatus).HasMaxLength(10).IsRequired();
        builder.Property(e => e.Notes).HasMaxLength(2000);

        builder.HasOne(e => e.Category).WithMany()
            .HasForeignKey(e => e.CategoryId).OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(e => e.DueDate);
        builder.HasIndex(e => e.ApprovalStatus);
    }
}
