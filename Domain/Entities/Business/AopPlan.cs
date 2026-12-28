using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

/// <summary>Annual Operating Plan (AOP) header for a company and calendar year.</summary>
public class AopPlan : ModificationAuditedEntity
{
    public string CompanyCode { get; set; } = "mebisoft";
    public int Year { get; set; }
    public string Currency { get; set; } = "VND";
    /// <summary>Optimistic concurrency token updated on every plan save.</summary>
    public string Version { get; set; } = Guid.NewGuid().ToString("N");

    public IList<AopPlanMonth> Months { get; set; } = [];
    public IList<AopPlanDocument> Documents { get; set; } = [];
}

public class AopPlanMonth : BaseEntity
{
    public ulong PlanId { get; set; }
    public int Month { get; set; }
    public string? Note { get; set; }

    public AopPlan Plan { get; set; } = null!;
    public IList<AopPlanRevenue> Revenues { get; set; } = [];
    public IList<AopPlanExpense> Expenses { get; set; } = [];
}

public class AopPlanRevenue : BaseEntity
{
    public ulong PlanMonthId { get; set; }
    public AopRevenueSource Source { get; set; }
    /// <summary>Null means not entered; 0 means explicitly confirmed as 0 VND.</summary>
    public long? AmountVnd { get; set; }

    public AopPlanMonth PlanMonth { get; set; } = null!;
}

public class AopPlanExpense : BaseEntity
{
    public ulong PlanMonthId { get; set; }
    public ulong CategoryId { get; set; }
    /// <summary>Null means not entered; 0 means explicitly confirmed as 0 VND.</summary>
    public long? AmountVnd { get; set; }

    public AopPlanMonth PlanMonth { get; set; } = null!;
    public CompanyExpenseCategory Category { get; set; } = null!;
}

public class AopPlanDocument : CreationAuditedEntity
{
    public ulong PlanId { get; set; }
    public int Month { get; set; }
    public AopDocumentGroup Group { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public ulong FileAttachmentId { get; set; }

    public AopPlan Plan { get; set; } = null!;
    public FileAttachment FileAttachment { get; set; } = null!;
}

/// <summary>Idempotent upload staging batch for AOP private files (mirrors ProjectDocumentUploadBatch).</summary>
public class AopDocumentUploadBatch : BaseEntity
{
    public string CompanyCode { get; set; } = "mebisoft";
    public int Year { get; set; }
    public int Month { get; set; }
    public Guid OperationId { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public long[] FileIds { get; set; } = [];
    public ulong CreatedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }
}
