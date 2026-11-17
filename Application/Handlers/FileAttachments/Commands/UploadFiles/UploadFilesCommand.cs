using System.ComponentModel.DataAnnotations;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.FileAttachments.Commands.UploadFiles;

public class UploadFilesCommand : IRequest<List<FileAttachment>>
{
    [Required] public required IFormFileCollection Files { get; set; }
    public StorageTypeEnum StorageType { get; set; } = StorageTypeEnum.Azure;
}