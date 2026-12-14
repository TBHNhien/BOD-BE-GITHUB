using Domain.Entities.Base;
using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectReportingConfiguration : IEntityTypeConfiguration<ProjectSalesAccount>,
    IEntityTypeConfiguration<ProjectContractValueReport>, IEntityTypeConfiguration<ProjectPhaseProgress>,
    IEntityTypeConfiguration<ProjectCostBreakdown>, IEntityTypeConfiguration<ProjectARReport>, IEntityTypeConfiguration<ProjectDocument>, IEntityTypeConfiguration<ProjectDocumentUploadBatch>
{
    public void Configure(EntityTypeBuilder<ProjectSalesAccount> b)
    {
        b.ToTable("project_sales_accounts"); b.HasKey(x => new { x.ProjectId, x.UserId });
        b.HasOne(x => x.Project).WithMany(x => x.SalesAccounts).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
    }
    private static void Report<T>(EntityTypeBuilder<T> b, string table) where T : BaseEntity
    {
        b.ToTable(table, t => t.HasTrigger(table + "_append_only"));
        b.Property<DateTime>("RecordedAt").HasDefaultValueSql("CURRENT_TIMESTAMP");
        b.HasIndex("ProjectId", "ReportDate", "RecordedAt", "Id").IsDescending(false, true, true, true);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey("CreatedByUserId").OnDelete(DeleteBehavior.Restrict);
    }
    private static void Money<T>(EntityTypeBuilder<T> b, string table, params string[] names) where T : class
    {
        foreach (var name in names) b.Property<decimal?>(name).HasPrecision(19, 2);
        b.Property<string>("Currency").HasMaxLength(3);
    }
    public void Configure(EntityTypeBuilder<ProjectContractValueReport> b)
    {
        Report(b, "project_contract_value_reports"); Money(b, "project_contract_value_reports", "ContractValue", "TaxAmount");
        b.Property(x => x.Reason).HasMaxLength(2000);
        b.ToTable(t => t.HasCheckConstraint("ck_contract_value_reports_amounts", "contract_value >= 0 AND tax_amount >= 0 AND contract_value <> 'NaN'::numeric AND tax_amount <> 'NaN'::numeric AND cardinality(changed_fields) > 0 AND changed_fields <@ ARRAY['ContractValue','TaxAmount']::text[]"));
        b.HasOne(x => x.Contract).WithMany(x => x.ValueReports).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ProjectPhaseProgress> b)
    {
        Report(b, "project_phase_progress_reports");
        b.Property(x => x.ProgressPercent).HasPrecision(5, 2); b.Property(x => x.PlannedProgressPercent).HasPrecision(5, 2);
        b.HasOne(x => x.Phase).WithMany(x => x.ProgressReports).HasForeignKey(x => new { x.ProjectId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_phase_progress_range", "progress_percent BETWEEN 0 AND 100 AND planned_progress_percent BETWEEN 0 AND 100"));
    }
    public void Configure(EntityTypeBuilder<ProjectCostBreakdown> b)
    {
        Report(b, "project_cost_breakdowns"); Money(b, "project_cost_breakdowns", "Personnel", "InfraCloud", "EquipmentIot", "Outsource", "Operations", "Other");
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasOne(x => x.Project).WithMany(x => x.CostBreakdowns).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_project_breakdown_amounts", "personnel >= 0 AND infra_cloud >= 0 AND equipment_iot >= 0 AND outsource >= 0 AND operations >= 0 AND other >= 0 AND personnel <> 'NaN'::numeric AND infra_cloud <> 'NaN'::numeric AND equipment_iot <> 'NaN'::numeric AND outsource <> 'NaN'::numeric AND operations <> 'NaN'::numeric AND other <> 'NaN'::numeric"));
    }
    public void Configure(EntityTypeBuilder<ProjectARReport> b)
    {
        Report(b, "project_ar_reports"); Money(b, "project_ar_reports", "Amount"); b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasOne(x => x.Project).WithMany(x => x.ARReports).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t => t.HasCheckConstraint("ck_project_ar_amount", "amount >= 0 AND amount <> 'NaN'::numeric"));
    }
    public void Configure(EntityTypeBuilder<ProjectDocument> b)
    {
        b.ToTable("project_documents", t =>
        {
            t.HasCheckConstraint("ck_project_document_type", "type IN ('CONTRACT','ADDENDUM','SOW','ACCEPTANCE')");
            t.HasCheckConstraint("ck_project_document_phase", "phase_id IS NULL OR type = 'ACCEPTANCE'");
        });
        b.Property(x => x.Type).HasMaxLength(30); b.Property(x => x.DocumentStatus).HasMaxLength(100);
        b.Property(x => x.DisplayName).HasMaxLength(255); b.Property(x => x.Notes).HasMaxLength(2000);
        b.Property(x => x.AllowAiRead).HasDefaultValue(true).IsRequired();
        b.HasOne(x => x.Project).WithMany(x => x.Documents).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Phase).WithMany().HasForeignKey(x => new { x.ProjectId, x.PhaseId }).HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileAttachmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasIndex(x => new { x.ProjectId, x.Type });
        b.HasIndex(x => new { x.ProjectId, x.FileAttachmentId }).IsUnique().HasFilter("deleted_at IS NULL");
    }
    public void Configure(EntityTypeBuilder<ProjectDocumentUploadBatch> b)
    {
        b.ToTable("project_document_upload_batches");
        b.HasIndex(x => new { x.ProjectId, x.OperationId }).IsUnique();
        b.Property(x => x.PayloadHash).HasMaxLength(64);
        b.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey(x => x.CreatedByUserId).OnDelete(DeleteBehavior.Restrict);
    }
}
