using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;
using Microsoft.AspNetCore.Http;

namespace Application.Handlers.Aop.Commands.UploadAopDocuments;

public sealed class UploadAopDocumentsCommand : IRequest<AppResponse<AopDocumentUploadResponse>>
{
    [JsonIgnore] public int Year { get; set; }
    [JsonIgnore] public int Month { get; set; }
    public Guid OperationId { get; set; }
    public IFormFileCollection Files { get; set; } = new FormFileCollection();
}
