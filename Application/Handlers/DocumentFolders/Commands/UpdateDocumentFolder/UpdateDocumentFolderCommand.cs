using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.DocumentFolders.Commands.UpdateDocumentFolder;

public class UpdateDocumentFolderCommand : IRequest<AppResponse<DocumentFolderResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public ulong? ParentId { get; set; }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string? Icon { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public DocumentAccessLevel AccessLevel { get; set; } = DocumentAccessLevel.ALL;
    public DocumentLanguage? Language { get; set; }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
