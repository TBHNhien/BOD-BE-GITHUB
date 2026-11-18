using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProduct;

public class DeleteProductCommandHandler(
    IProductRepository productRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<DeleteProductCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id, cancellationToken: cancellationToken);

        if (product == null)
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        await unitOfWork.ExecuteInTransactionAsync(ct =>
        {
            productRepository.Remove(product);
            return productRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(MessageConstants.Product.DeletedSuccessfully);
    }
}
