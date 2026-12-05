using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductAiModel;

public class DeleteProductAiModelCommand : IRequest<AppResponse>
{
    public ulong ProductId { get; set; }
    public ulong AiModelId { get; set; }
}
