using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using MediatR;

namespace Application.Handlers.Aop.Commands.CreateAopDocument;

public sealed class CreateAopDocumentCommand : IRequest<AppResponse<AopDocumentDto>>
{
    [JsonIgnore] public int Year { get; set; }
    [JsonIgnore] public int Month { get; set; }

    [JsonNumberHandling(JsonNumberHandling.AllowReadingFromString)]
    public ulong FileId { get; set; }

    public string Group { get; set; } = string.Empty;
    public string? DisplayName { get; set; }
}
