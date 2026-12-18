using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProductDocument;

public class CreateProductDocumentCommand : IRequest<AppResponse<ProductDocumentResponse>>
{
    [JsonIgnore] public ulong ProductId { get; set; }
    public ProductDocumentType Type { get; set; }
    public string DisplayName { get; set; } = string.Empty;
    public DateOnly? DocumentDate { get; set; }
    public string? Notes { get; set; }
    public ulong FileAttachmentId { get; set; }
    public bool AllowAiRead { get; set; } = true;
}
