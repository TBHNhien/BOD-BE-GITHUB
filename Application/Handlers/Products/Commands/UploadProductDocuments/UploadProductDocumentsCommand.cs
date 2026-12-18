using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Products.Commands.UploadProductDocuments;

public class UploadProductDocumentsCommand : IRequest<AppResponse<ProductDocumentUploadResponse>>
{
    [JsonIgnore] public ulong ProductId { get; set; }
    public Guid OperationId { get; set; }
    public IFormFileCollection Files { get; set; } = new FormFileCollection();
}
