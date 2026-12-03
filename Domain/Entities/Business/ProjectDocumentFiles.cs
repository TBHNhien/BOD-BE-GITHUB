using Domain.Entities.System;
using Domain.Enums;

namespace Domain.Entities.Business;

public class ProjectContractFile
{
    public ulong ProjectId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProjectDocumentFileRole FileRole { get; set; }
    public string? Caption { get; set; }
    public ulong AttachedByUserId { get; set; }
    public DateTime AttachedAt { get; set; }
    public ProjectContract Contract { get; set; } = null!;
    public FileAttachment File { get; set; } = null!;
}

public class ProjectAddendumFile
{
    public ulong ProjectId { get; set; }
    public ulong AddendumId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProjectDocumentFileRole FileRole { get; set; }
    public string? Caption { get; set; }
    public ulong AttachedByUserId { get; set; }
    public DateTime AttachedAt { get; set; }
    public ProjectContractAddendum Addendum { get; set; } = null!;
    public FileAttachment File { get; set; } = null!;
}

public class ProjectSowVersionFile
{
    public ulong ProjectId { get; set; }
    public ulong SowVersionId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProjectDocumentFileRole FileRole { get; set; }
    public string? Caption { get; set; }
    public ulong AttachedByUserId { get; set; }
    public DateTime AttachedAt { get; set; }
    public ProjectSowVersion SowVersion { get; set; } = null!;
    public FileAttachment File { get; set; } = null!;
}

public class ProjectAcceptanceFile
{
    public ulong ProjectId { get; set; }
    public ulong AcceptanceId { get; set; }
    public ulong FileAttachmentId { get; set; }
    public ProjectDocumentFileRole FileRole { get; set; }
    public string? Caption { get; set; }
    public ulong AttachedByUserId { get; set; }
    public DateTime AttachedAt { get; set; }
    public ProjectAcceptance Acceptance { get; set; } = null!;
    public FileAttachment File { get; set; } = null!;
}
