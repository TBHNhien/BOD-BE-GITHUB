using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public class Project : DeletionAuditedEntity
{
    public long Revision { get; set; }
    public string? LastChangeReason { get; set; }
    public string Code { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public ulong? ManagerUserId { get; set; }
    public ulong? CustomerPartnerId { get; set; }
    public ulong? LogoFileId { get; set; }
    public string ArchitectureType { get; set; } = string.Empty;
    public string TechnologyStack { get; set; } = string.Empty;
    public string Objective { get; set; } = string.Empty;
    public string BusinessValue { get; set; } = string.Empty;
    public int? Headcount { get; set; }
    public decimal? EstimatedManMonths { get; set; }
    /// <summary>Sales commission of the won deal, paid once when the project starts. Null means not entered.</summary>
    public decimal? CommissionAmount { get; set; }
    /// <summary>Sales commission percentage (0-100), stored independently from <see cref="CommissionAmount"/>. Null means not entered.</summary>
    public decimal? CommissionPercent { get; set; }
    public int? ResourceDev { get; set; }
    public int? ResourceBa { get; set; }
    public int? ResourceQa { get; set; }
    public int? ResourceImplementation { get; set; }
    public int? ResourceSupportOps { get; set; }
    public int? ResourcePmo { get; set; }
    public decimal? ResourceDevCost { get; set; }
    public decimal? ResourceBaCost { get; set; }
    public decimal? ResourceQaCost { get; set; }
    public decimal? ResourceImplementationCost { get; set; }
    public decimal? ResourceSupportOpsCost { get; set; }
    public decimal? ResourcePmoCost { get; set; }
    public string Currency { get; set; } = "VND";
    public bool ReceiptsIncludeVat { get; set; } = true;
    public string Status { get; set; } = string.Empty;
    public string ScheduleStatus { get; set; } = string.Empty;
    public decimal? ProgressPercent { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? ActualStartDate { get; set; }
    public DateOnly? PlannedEndDate { get; set; }
    public DateOnly? PlannedAcceptanceDate { get; set; }
    public DateOnly? ActualEndDate { get; set; }

    public ApplicationUser? ManagerUser { get; set; }
    public Partner? CustomerPartner { get; set; }
    public FileAttachment? LogoFile { get; set; }
    public ProjectConfiguration? Configuration { get; set; }
    public ProjectContract? Contract { get; set; }
    public IList<ProjectPhase> Phases { get; set; } = [];
    public IList<ProjectProgressHistory> ProgressHistories { get; set; } = [];
    public IList<ProjectFinance> Finances { get; set; } = [];
    public IList<ProjectProduct> ProjectProducts { get; set; } = [];
    public IList<SaasSubscription> SaasSubscriptions { get; set; } = [];
    public IList<ProjectIndustry> ProjectIndustries { get; set; } = [];
    public IList<ProjectPartner> ProjectPartners { get; set; } = [];
    public IList<ProjectContact> ProjectContacts { get; set; } = [];
    public IList<ProjectSalesAccount> SalesAccounts { get; set; } = [];
    public IList<ProjectCostBreakdown> CostBreakdowns { get; set; } = [];
    public IList<ProjectARReport> ARReports { get; set; } = [];
    public IList<ProjectDocument> Documents { get; set; } = [];
    public IList<ProjectResource> Resources { get; set; } = [];
}
