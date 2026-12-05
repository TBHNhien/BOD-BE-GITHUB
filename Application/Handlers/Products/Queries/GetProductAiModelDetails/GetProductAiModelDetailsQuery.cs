using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiModelDetails;

public class GetProductAiModelDetailsQuery : IRequest<AppResponse<ProductAiModelResponse>>
{
    public ulong ProductId { get; set; }
    public ulong AiModelId { get; set; }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
}
