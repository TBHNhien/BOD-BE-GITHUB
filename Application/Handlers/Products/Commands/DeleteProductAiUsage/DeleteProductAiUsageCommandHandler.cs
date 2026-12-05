using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductAiUsage;

public class DeleteProductAiUsageCommandHandler(
    IProductRepository productRepository,
    IProductAiUsageRepository aiUsageRepository
) : IRequestHandler<DeleteProductAiUsageCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        DeleteProductAiUsageCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var usage = await aiUsageRepository.FirstOrDefaultAsync(
            predicate: u => u.Id == request.UsageId &&
                            u.ProductAiModel.ProductId == request.ProductId &&
                            u.ProductAiModel.DeletedAt == null,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (usage == null)
            return AppResponse.Fail(MessageConstants.ProductAiUsage.NotFound, statusCode: HttpStatusCode.NotFound);

        aiUsageRepository.Remove(usage);
        await aiUsageRepository.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.ProductAiUsage.DeletedSuccessfully);
    }
}
