using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.FileAttachments.Commands;

public class UploadBase64FilesCommand : IRequest<List<FileAttachment>>
{
    [Required] public required List<Base64FileDefinition> Files { get; set; }
    public StorageTypeEnum StorageType { get; set; } = StorageTypeEnum.Azure;
}