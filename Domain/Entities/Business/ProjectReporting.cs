using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class ProjectSalesAccount
{
    public ulong ProjectId { get; set; }
    public ulong UserId { get; set; }
    public DateTime CreatedAt { get; set; }
    public Project Project { get; set; } = null!;
    public ApplicationUser User { get; set; } = null!;
}

public class ProjectContractValueReport : BaseEntity
{
    public string[] ChangedFields { get; set; } = [];
    public ulong ProjectId { get; set; }
    public DateOnly ReportDate { get; set; }
    public DateTime RecordedAt { get; set; }
    public decimal? ContractValue { get; set; }
    public decimal? TaxAmount { get; set; }
    public string Currency { get; set; } = "VND";
    public ulong CreatedByUserId { get; set; }
    public long ProjectRevision { get; set; }
    public Guid? ChangeSetId { get; set; }
    public string? Reason { get; set; }
    public ProjectContract Contract { get; set; } = null!;
}

public class ProjectPhaseProgress : BaseEntity
{
    public string[] ChangedFields { get; set; } = [];
    public ulong ProjectId { get; set; }
    public ulong PhaseId { get; set; }
    public DateOnly ReportDate { get; set; }
    public DateTime RecordedAt { get; set; }
    public decimal? ProgressPercent { get; set; }
    public decimal? PlannedProgressPercent { get; set; }
    public ulong CreatedByUserId { get; set; }
    public ProjectPhase Phase { get; set; } = null!;
}

public class ProjectCostBreakdown : BaseEntity
{
    public ulong ProjectId { get; set; }
    public DateOnly? ReportDate { get; set; }
    public DateTime RecordedAt { get; set; }
    public decimal? Personnel { get; set; }
    public decimal? InfraCloud { get; set; }
    public decimal? EquipmentIot { get; set; }
    public decimal? Outsource { get; set; }
    public decimal? Operations { get; set; }
    public decimal? Other { get; set; }
    public string Currency { get; set; } = "VND";
    public ulong CreatedByUserId { get; set; }
    public long ProjectRevision { get; set; }
    public Guid? ChangeSetId { get; set; }
    public string? Notes { get; set; }
    public Project Project { get; set; } = null!;
}

public class ProjectARReport : BaseEntity
{
    public ulong ProjectId { get; set; }
    public DateOnly ReportDate { get; set; }
    public DateTime RecordedAt { get; set; }
    public decimal? Amount { get; set; }
    public string Currency { get; set; } = "VND";
    public ulong CreatedByUserId { get; set; }
    public long ProjectRevision { get; set; }
    public Guid? ChangeSetId { get; set; }
    public string? Notes { get; set; }
    public Project Project { get; set; } = null!;
}

public enum ProjectDocumentType
{
    CONTRACT,
    ADDENDUM,
    SOW,
    ACCEPTANCE,
    LIQUIDATION,
    INVOICE,
    PAYMENT_REQUEST
}

public class ProjectDocument : DeletionAuditedEntity
{
    public ulong ProjectId { get; set; }
    public ulong? PhaseId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProjectDocumentType Type { get; set; }
    public string DisplayName { get; set; } = "";
    public string? DocumentStatus { get; set; }
    public DateOnly? DocumentDate { get; set; }
    public string? Notes { get; set; }
    public bool AllowAiRead { get; set; } = true;
    public Project Project { get; set; } = null!;
    public ProjectPhase? Phase { get; set; }
    public FileAttachment File { get; set; } = null!;
}

public class ProjectDocumentUploadBatch : BaseEntity
{
    public ulong ProjectId { get; set; }
    public Guid OperationId { get; set; }
    public string PayloadHash { get; set; } = "";
    public long[] FileIds { get; set; } = [];
    public ulong CreatedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }
}
