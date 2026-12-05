using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductAiModel;

public class DeleteProductAiModelCommandHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<DeleteProductAiModelCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        DeleteProductAiModelCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var entity = await aiModelRepository.FirstOrDefaultAsync(
            predicate: m => m.ProductId == request.ProductId && m.Id == request.AiModelId,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (entity == null)
            return AppResponse.Fail(MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        aiModelRepository.Remove(entity);
        await aiModelRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.ProductAiModel.DeletedSuccessfully);
    }
}
