using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class AccountingDocument : DeletionAuditedEntity
{
    public ulong? ParentDocumentId { get; set; }
    public ulong CategoryId { get; set; }
    public int Year { get; set; }
    public string Title { get; set; } = string.Empty;
    public string? PeriodLabel { get; set; }
    public DateOnly DocumentDate { get; set; }
    public AccountingDocumentStatus Status { get; set; } = AccountingDocumentStatus.RECONCILING;
    public bool AllowAiRead { get; set; } = true;
    public ulong FileAttachmentId { get; set; }

    public AccountingDocumentCategory Category { get; set; } = null!;
    public FileAttachment FileAttachment { get; set; } = null!;
    public AccountingDocument? ParentDocument { get; set; }
    public IList<AccountingDocument> Children { get; set; } = [];
}
