using Domain.Entities.Business;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class AopPlanConfiguration : IEntityTypeConfiguration<AopPlan>
{
    public void Configure(EntityTypeBuilder<AopPlan> builder)
    {
        builder.ToTable("aop_plans", table =>
        {
            table.HasCheckConstraint("ck_aop_plans_year", "year >= 2020 AND year <= 2100");
            table.HasCheckConstraint("ck_aop_plans_company_code", "company_code ~ '[^[:space:]]'");
        });

        builder.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.Currency).HasMaxLength(10).IsRequired().HasDefaultValue("VND");
        builder.Property(x => x.Version).HasMaxLength(64).IsRequired();

        builder.HasIndex(x => new { x.CompanyCode, x.Year })
            .IsUnique()
            .HasDatabaseName("ix_aop_plans_company_code_year");

        builder.HasMany(x => x.Months)
            .WithOne(x => x.Plan)
            .HasForeignKey(x => x.PlanId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Documents)
            .WithOne(x => x.Plan)
            .HasForeignKey(x => x.PlanId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AopPlanMonthConfiguration : IEntityTypeConfiguration<AopPlanMonth>
{
    public void Configure(EntityTypeBuilder<AopPlanMonth> builder)
    {
        builder.ToTable("aop_plan_months", table =>
        {
            table.HasCheckConstraint("ck_aop_plan_months_month", "month >= 1 AND month <= 12");
        });

        builder.Property(x => x.Note).HasMaxLength(2000);

        builder.HasIndex(x => new { x.PlanId, x.Month })
            .IsUnique()
            .HasDatabaseName("ix_aop_plan_months_plan_id_month");

        builder.HasMany(x => x.Revenues)
            .WithOne(x => x.PlanMonth)
            .HasForeignKey(x => x.PlanMonthId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasMany(x => x.Expenses)
            .WithOne(x => x.PlanMonth)
            .HasForeignKey(x => x.PlanMonthId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public class AopPlanRevenueConfiguration : IEntityTypeConfiguration<AopPlanRevenue>
{
    public void Configure(EntityTypeBuilder<AopPlanRevenue> builder)
    {
        builder.ToTable("aop_plan_revenues", table =>
        {
            table.HasCheckConstraint("ck_aop_plan_revenues_amount", "amount_vnd IS NULL OR amount_vnd >= 0");
        });

        builder.HasIndex(x => new { x.PlanMonthId, x.Source })
            .IsUnique()
            .HasDatabaseName("ix_aop_plan_revenues_plan_month_id_source");
    }
}

public class AopPlanExpenseConfiguration : IEntityTypeConfiguration<AopPlanExpense>
{
    public void Configure(EntityTypeBuilder<AopPlanExpense> builder)
    {
        builder.ToTable("aop_plan_expenses", table =>
        {
            table.HasCheckConstraint("ck_aop_plan_expenses_amount", "amount_vnd IS NULL OR amount_vnd >= 0");
        });

        builder.HasIndex(x => new { x.PlanMonthId, x.CategoryId })
            .IsUnique()
            .HasDatabaseName("ix_aop_plan_expenses_plan_month_id_category_id");

        builder.HasOne(x => x.Category)
            .WithMany()
            .HasForeignKey(x => x.CategoryId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AopPlanDocumentConfiguration : IEntityTypeConfiguration<AopPlanDocument>
{
    public void Configure(EntityTypeBuilder<AopPlanDocument> builder)
    {
        builder.ToTable("aop_plan_documents", table =>
        {
            table.HasCheckConstraint("ck_aop_plan_documents_month", "month >= 1 AND month <= 12");
        });

        builder.Property(x => x.DisplayName).HasMaxLength(255).IsRequired();

        builder.HasIndex(x => new { x.PlanId, x.Month })
            .HasDatabaseName("ix_aop_plan_documents_plan_id_month");

        builder.HasIndex(x => x.FileAttachmentId)
            .IsUnique()
            .HasDatabaseName("ix_aop_plan_documents_file_attachment_id");

        builder.HasOne(x => x.FileAttachment)
            .WithMany()
            .HasForeignKey(x => x.FileAttachmentId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public class AopDocumentUploadBatchConfiguration : IEntityTypeConfiguration<AopDocumentUploadBatch>
{
    public void Configure(EntityTypeBuilder<AopDocumentUploadBatch> builder)
    {
        builder.ToTable("aop_document_upload_batches", table =>
        {
            table.HasCheckConstraint("ck_aop_document_upload_batches_year", "year >= 2020 AND year <= 2100");
            table.HasCheckConstraint("ck_aop_document_upload_batches_month", "month >= 1 AND month <= 12");
            table.HasCheckConstraint("ck_aop_document_upload_batches_company_code", "company_code ~ '[^[:space:]]'");
        });

        builder.Property(x => x.CompanyCode).HasMaxLength(50).IsRequired();
        builder.Property(x => x.PayloadHash).HasMaxLength(128).IsRequired();
        builder.Property(x => x.FileIds).HasColumnType("bigint[]").IsRequired();

        builder.HasIndex(x => new { x.CompanyCode, x.Year, x.Month, x.OperationId })
            .IsUnique()
            .HasDatabaseName("ix_aop_document_upload_batches_scope_operation_id");
    }
}
