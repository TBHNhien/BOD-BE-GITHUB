using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductAiUsages;

public class GetProductAiUsagesQuery : IRequest<AppResponse<IPaginate<ProductAiUsageResponse>>>
{
    public ulong ProductId { get; set; }
    public ulong? AiModelId { get; set; }
    public string? Search { get; set => field = value?.Trim(); }
    public DateOnly? FromDate { get; set; }
    public DateOnly? ToDate { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
