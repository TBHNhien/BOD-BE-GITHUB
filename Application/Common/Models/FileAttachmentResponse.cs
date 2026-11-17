using Domain.Entities.Base;
using Domain.Enums;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;

namespace Application.Common.Models;

public class FileAttachmentResponse : CreationAuditedEntity
{
    public string FileName { get; set; } = string.Empty;
    public string FilePath { get; set; } = string.Empty;
    public string? ThumbnailPath { get; set; }
    public StorageTypeEnum StorageType { get; set; } = StorageTypeEnum.Azure;
    public string? ContentType { get; set; }
    public long Size { get; set; }
    [NotMapped] public string? PublicUrl { get; set; } = string.Empty;
}
