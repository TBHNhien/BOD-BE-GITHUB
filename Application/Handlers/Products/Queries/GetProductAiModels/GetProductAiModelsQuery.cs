using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiModels;

public class GetProductAiModelsQuery : IRequest<AppResponse<List<ProductAiModelResponse>>>
{
    public ulong ProductId { get; set; }
    public string? Status
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim().ToUpperInvariant();
    }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}
