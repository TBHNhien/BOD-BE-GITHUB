using Domain.Entities.Base;
using Domain.Entities.Business;
using Domain.Entities.System;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infrastructure.Configurations.Business;

public class ProjectDossierConfiguration :
    IEntityTypeConfiguration<ProjectContractAddendum>, IEntityTypeConfiguration<ProjectContractAddendumPhase>,
    IEntityTypeConfiguration<ProjectSow>, IEntityTypeConfiguration<ProjectSowVersion>,
    IEntityTypeConfiguration<ProjectSowVersionPhase>, IEntityTypeConfiguration<ProjectAcceptance>,
    IEntityTypeConfiguration<ProjectAcceptancePhase>, IEntityTypeConfiguration<ProjectAcceptancePhaseSow>,
    IEntityTypeConfiguration<ProjectAcceptanceAddendum>, IEntityTypeConfiguration<ProjectContractFile>,
    IEntityTypeConfiguration<ProjectAddendumFile>, IEntityTypeConfiguration<ProjectSowVersionFile>,
    IEntityTypeConfiguration<ProjectAcceptanceFile>
{
    private static void Document<T>(EntityTypeBuilder<T> b, string table) where T : DeletionAuditedEntity
    {
        b.ToTable(table);
        b.HasAlternateKey("ProjectId", "Id");
        b.Property<string>("Name").HasMaxLength(200).IsRequired();
        b.Property<string?>("Summary").HasMaxLength(2000);
        foreach (var name in new[] { "OurSignerName", "OurSignerTitle", "CustomerSignerName", "CustomerSignerTitle" })
            b.Property<string?>(name).HasMaxLength(200);
        b.Property<string?>("MissingSignedCopyReason").HasMaxLength(2000);
        b.Property<string?>("VoidReason").HasMaxLength(2000);
        foreach (var name in new[] { "OwnerUserId", "ConfirmedByUserId", "VoidedByUserId" })
            b.HasOne<ApplicationUser>().WithMany().HasForeignKey(name).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectContractAddendum> b)
    {
        Document(b, "project_contract_addenda");
        b.Property(x => x.Number).HasMaxLength(100);
        b.Property(x => x.NormalizedNumber).HasMaxLength(100);
        b.Property(x => x.ChangeSummary).HasMaxLength(2000);
        b.Property(x => x.NewPaymentTerms).HasMaxLength(2000);
        b.Property(x => x.ValueDelta).HasPrecision(19, 2);
        b.Property(x => x.TaxDelta).HasPrecision(19, 2);
        b.HasIndex(x => new { x.ProjectId, x.NormalizedNumber }).IsUnique();
        b.HasIndex(x => new { x.ProjectId, x.Status, x.EffectiveDate });
        b.HasIndex(x => new { x.ProjectId, x.ApplicationOrder }).IsUnique().HasFilter("replaces_addendum_id IS NULL");
        b.HasIndex(x => new { x.ProjectId, x.ReplacesAddendumId }).IsUnique()
            .HasFilter("status = 'SIGNED' AND replaces_addendum_id IS NOT NULL");
        b.HasOne(x => x.Contract).WithMany(x => x.Addenda).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectContractAddendum>().WithMany().HasForeignKey(x => new { x.ProjectId, x.ReplacesAddendumId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_addenda_status", "status IN ('DRAFT','PENDING_SIGNATURE','SIGNED','CANCELLED','VOIDED')");
            t.HasCheckConstraint("ck_addenda_scope", "affected_scope IN ('WHOLE_PROJECT','SELECTED_PHASES')");
            t.HasCheckConstraint("ck_addenda_amounts", "value_delta <> 'NaN'::numeric AND (tax_delta IS NULL OR tax_delta <> 'NaN'::numeric) AND (affects_value OR value_delta = 0)");
            t.HasCheckConstraint("ck_addenda_signed", "status <> 'SIGNED' OR (number IS NOT NULL AND btrim(number) <> '' AND signed_date IS NOT NULL AND effective_date IS NOT NULL AND confirmed_by_user_id IS NOT NULL AND confirmed_at IS NOT NULL)");
            t.HasCheckConstraint("ck_addenda_replacement", "replaces_addendum_id IS NULL OR replaces_addendum_id <> id");
        });
    }

    public void Configure(EntityTypeBuilder<ProjectSow> b)
    {
        b.ToTable("project_sows");
        b.Property(x => x.Id).UseIdentityByDefaultColumn();
        b.HasAlternateKey(x => new { x.ProjectId, x.Id });
        b.Property(x => x.Number).HasMaxLength(100);
        b.Property(x => x.NormalizedNumber).HasMaxLength(100);
        b.HasIndex(x => new { x.ProjectId, x.NormalizedNumber }).IsUnique();
        b.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectSowVersion>().WithMany().HasForeignKey(x => new { x.ProjectId, x.CurrentVersionId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectSowVersion> b)
    {
        Document(b, "project_sow_versions");
        b.HasAlternateKey(x => new { x.ProjectId, x.SowId, x.Id });
        b.HasIndex(x => new { x.SowId, x.VersionNumber }).IsUnique();
        b.HasIndex(x => x.SowId).IsUnique().HasFilter("status IN ('DRAFT','PENDING_CONFIRMATION') AND deleted_at IS NULL");
        b.HasOne(x => x.Sow).WithMany(x => x.Versions).HasForeignKey(x => new { x.ProjectId, x.SowId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectSowVersion>().WithMany().HasForeignKey(x => new { x.ProjectId, x.SowId, x.PreviousVersionId })
            .HasPrincipalKey(x => new { x.ProjectId, x.SowId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectContractAddendum>().WithMany().HasForeignKey(x => new { x.ProjectId, x.BasisAddendumId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.Property(x => x.ConfirmationDescription).HasMaxLength(2000);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_sow_versions_status", "status IN ('DRAFT','PENDING_CONFIRMATION','CONFIRMED','CANCELLED','VOIDED')");
            t.HasCheckConstraint("ck_sow_versions_number", "version_number > 0");
            t.HasCheckConstraint("ck_sow_versions_dates", "planned_start_date IS NULL OR planned_end_date IS NULL OR planned_start_date <= planned_end_date");
            t.HasCheckConstraint("ck_sow_versions_confirmed", "status <> 'CONFIRMED' OR (confirmation_method IN ('SIGNED_DOCUMENT','EMAIL','OTHER') AND confirmation_date IS NOT NULL AND confirmed_by_user_id IS NOT NULL AND confirmed_at IS NOT NULL)");
        });
    }

    public void Configure(EntityTypeBuilder<ProjectAcceptance> b)
    {
        Document(b, "project_acceptances");
        b.Property(x => x.Number).HasMaxLength(100);
        b.Property(x => x.NormalizedNumber).HasMaxLength(100);
        b.Property(x => x.ResultSummary).HasMaxLength(2000);
        b.Property(x => x.OpenIssues).HasMaxLength(2000);
        b.Property(x => x.Currency).HasMaxLength(3);
        b.Property(x => x.ReportedCumulativeAmount).HasPrecision(19, 2);
        b.HasIndex(x => new { x.ProjectId, x.NormalizedNumber }).IsUnique();
        b.HasIndex(x => new { x.ProjectId, x.Status, x.AcceptanceDate });
        b.HasIndex(x => new { x.ProjectId, x.ReplacesAcceptanceId }).IsUnique()
            .HasFilter("status = 'SIGNED' AND replaces_acceptance_id IS NOT NULL");
        b.HasOne(x => x.Contract).WithMany().HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectAcceptance>().WithMany().HasForeignKey(x => new { x.ProjectId, x.ReplacesAcceptanceId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.ToTable(t =>
        {
            t.HasCheckConstraint("ck_acceptances_status", "status IN ('DRAFT','PENDING_SIGNATURE','SIGNED','CANCELLED','VOIDED')");
            t.HasCheckConstraint("ck_acceptances_signed", "status <> 'SIGNED' OR (number IS NOT NULL AND btrim(number) <> '' AND signed_date IS NOT NULL AND acceptance_date IS NOT NULL AND confirmed_at IS NOT NULL AND confirmed_by_user_id IS NOT NULL)");
            t.HasCheckConstraint("ck_acceptances_reported_amount", "reported_cumulative_amount IS NULL OR (reported_cumulative_amount >= 0 AND reported_cumulative_amount <> 'NaN'::numeric)");
            t.HasCheckConstraint("ck_acceptances_replacement", "replaces_acceptance_id IS NULL OR replaces_acceptance_id <> id");
        });
    }

    public void Configure(EntityTypeBuilder<ProjectContractAddendumPhase> b)
    {
        b.ToTable("project_contract_addendum_phases");
        b.HasKey(x => new { x.AddendumId, x.PhaseId });
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.PhaseId);
        b.HasOne(x => x.Addendum).WithMany(x => x.Phases).HasForeignKey(x => new { x.ProjectId, x.AddendumId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectPhase>().WithMany().HasForeignKey(x => new { x.ProjectId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectSowVersionPhase> b)
    {
        b.ToTable("project_sow_version_phases");
        b.HasKey(x => new { x.SowVersionId, x.PhaseId });
        b.HasAlternateKey(x => new { x.ProjectId, x.SowVersionId, x.PhaseId });
        b.Property(x => x.Notes).HasMaxLength(2000);
        b.HasIndex(x => x.PhaseId);
        b.HasOne(x => x.SowVersion).WithMany(x => x.Phases).HasForeignKey(x => new { x.ProjectId, x.SowVersionId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectPhase>().WithMany().HasForeignKey(x => new { x.ProjectId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectAcceptancePhase> b)
    {
        b.ToTable("project_acceptance_phases", t => t.HasCheckConstraint("ck_acceptance_phases_value",
            "(value_kind = 'TECHNICAL_ONLY' AND accepted_value IS NULL) OR (value_kind = 'MONETARY' AND accepted_value IS NOT NULL AND accepted_value >= 0 AND accepted_value <> 'NaN'::numeric)"));
        b.HasKey(x => new { x.AcceptanceId, x.PhaseId });
        b.HasAlternateKey(x => new { x.ProjectId, x.AcceptanceId, x.PhaseId });
        b.Property(x => x.AcceptedContent).HasMaxLength(4000);
        b.Property(x => x.RemainingIssues).HasMaxLength(2000);
        b.Property(x => x.AcceptedValue).HasPrecision(19, 2);
        b.HasIndex(x => x.PhaseId);
        b.HasOne(x => x.Acceptance).WithMany(x => x.Phases).HasForeignKey(x => new { x.ProjectId, x.AcceptanceId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectPhase>().WithMany().HasForeignKey(x => new { x.ProjectId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectAcceptancePhaseSow> b)
    {
        b.ToTable("project_acceptance_phase_sows");
        b.HasKey(x => new { x.AcceptanceId, x.PhaseId, x.SowVersionId });
        b.HasOne(x => x.AcceptancePhase).WithMany(x => x.Sows).HasForeignKey(x => new { x.ProjectId, x.AcceptanceId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.AcceptanceId, x.PhaseId }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectSowVersionPhase>().WithMany().HasForeignKey(x => new { x.ProjectId, x.SowVersionId, x.PhaseId })
            .HasPrincipalKey(x => new { x.ProjectId, x.SowVersionId, x.PhaseId }).OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectAcceptanceAddendum> b)
    {
        b.ToTable("project_acceptance_addenda");
        b.HasKey(x => new { x.AcceptanceId, x.AddendumId });
        b.HasOne(x => x.Acceptance).WithMany(x => x.Addenda).HasForeignKey(x => new { x.ProjectId, x.AcceptanceId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<ProjectContractAddendum>().WithMany().HasForeignKey(x => new { x.ProjectId, x.AddendumId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
    }

    private static void FileColumns<T>(EntityTypeBuilder<T> b, string table) where T : class
    {
        b.ToTable(table);
        b.Property<string?>("Caption").HasMaxLength(500);
        b.HasOne<ApplicationUser>().WithMany().HasForeignKey("AttachedByUserId").OnDelete(DeleteBehavior.Restrict);
    }

    public void Configure(EntityTypeBuilder<ProjectContractFile> b)
    {
        FileColumns(b, "project_contract_files");
        b.HasKey(x => new { x.ProjectId, x.FileAttachmentId });
        b.HasOne(x => x.Contract).WithMany(x => x.Files).HasForeignKey(x => x.ProjectId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileAttachmentId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ProjectAddendumFile> b)
    {
        FileColumns(b, "project_addendum_files");
        b.HasKey(x => new { x.AddendumId, x.FileAttachmentId });
        b.HasOne(x => x.Addendum).WithMany(x => x.Files).HasForeignKey(x => new { x.ProjectId, x.AddendumId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileAttachmentId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ProjectSowVersionFile> b)
    {
        FileColumns(b, "project_sow_version_files");
        b.HasKey(x => new { x.SowVersionId, x.FileAttachmentId });
        b.HasOne(x => x.SowVersion).WithMany(x => x.Files).HasForeignKey(x => new { x.ProjectId, x.SowVersionId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileAttachmentId).OnDelete(DeleteBehavior.Restrict);
    }
    public void Configure(EntityTypeBuilder<ProjectAcceptanceFile> b)
    {
        FileColumns(b, "project_acceptance_files");
        b.HasKey(x => new { x.AcceptanceId, x.FileAttachmentId });
        b.HasOne(x => x.Acceptance).WithMany(x => x.Files).HasForeignKey(x => new { x.ProjectId, x.AcceptanceId })
            .HasPrincipalKey(x => new { x.ProjectId, x.Id }).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.File).WithMany().HasForeignKey(x => x.FileAttachmentId).OnDelete(DeleteBehavior.Restrict);
    }
}
