using System.ComponentModel.DataAnnotations.Schema;
using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.System;

public class FileAttachment : CreationAuditedEntity
{
    public FileAccessScope AccessScope { get; set; }
    public ulong? OwnerProjectId { get; set; }
    public ulong? OwnerProductId { get; set; }
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public StorageTypeEnum StorageType { get; set; } = StorageTypeEnum.Azure;
    public string? ContentType { get; set; }
    public long Size { get; set; }
    [NotMapped] public string? PublicUrl { get; set; } = string.Empty;

    public ApplicationUser? Creator { get; set; }
}
