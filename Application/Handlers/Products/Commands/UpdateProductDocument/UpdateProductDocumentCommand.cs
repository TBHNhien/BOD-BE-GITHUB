using System.Runtime.CompilerServices;
using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductDocument;

public class UpdateProductDocumentCommand : IRequest<AppResponse<ProductDocumentResponse>>
{
    private readonly HashSet<string> _specified = [];

    [JsonIgnore] public ulong ProductId { get; set; }
    [JsonIgnore] public ulong DocumentId { get; set; }

    public ProductDocumentType? Type { get; set => field = Track(value); }
    public string? DisplayName { get; set => field = Track(value); }
    public DateOnly? DocumentDate { get; set => field = Track(value); }
    public string? Notes { get; set => field = Track(value); }
    public ulong? FileAttachmentId { get; set => field = Track(value); }
    public bool? AllowAiRead { get; set => field = Track(value); }

    internal bool Specifies(string name) => _specified.Contains(name);

    private T Track<T>(T value, [CallerMemberName] string name = "")
    {
        _specified.Add(name);
        return value;
    }
}
