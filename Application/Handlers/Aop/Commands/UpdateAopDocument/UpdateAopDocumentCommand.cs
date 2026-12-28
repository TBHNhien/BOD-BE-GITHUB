using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Commands.UpdateAopDocument;

public sealed class UpdateAopDocumentCommand : IRequest<AppResponse<AopDocumentDto>>
{
    [JsonIgnore] public int Year { get; set; }
    [JsonIgnore] public ulong DocumentId { get; set; }

    public int? Month { get; set; }
    public string? Group { get; set; }
    public string? DisplayName { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public ulong? FileId { get; set; }
}
