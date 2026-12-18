using Domain.Entities.Base;
using Domain.Entities.System;

namespace Domain.Entities.Business;

public enum ProductDocumentType
{
    INTRODUCTION,
    CONTRACT_TEMPLATE
}

public class ProductDocument : DeletionAuditedEntity
{
    public ulong ProductId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProductDocumentType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateOnly? DocumentDate { get; set; }
    public string? Notes { get; set; }
    public bool AllowAiRead { get; set; } = true;

    public Product Product { get; set; } = null!;
    public FileAttachment File { get; set; } = null!;
}

public class ProductDocumentUploadBatch : BaseEntity
{
    public ulong ProductId { get; set; }
    public Guid OperationId { get; set; }
    public string PayloadHash { get; set; } = string.Empty;
    public long[] FileIds { get; set; } = [];
    public ulong CreatedByUserId { get; set; }
    public DateTime RecordedAt { get; set; }
}
