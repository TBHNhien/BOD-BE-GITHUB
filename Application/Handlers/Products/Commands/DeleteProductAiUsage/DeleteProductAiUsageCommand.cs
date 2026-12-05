using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductAiUsage;

public class DeleteProductAiUsageCommand : IRequest<AppResponse>
{
    public ulong ProductId { get; set; }
    public ulong UsageId { get; set; }
}
