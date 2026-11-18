using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler(
    IProductRepository productRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateProductCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        var product = await productRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id, cancellationToken: cancellationToken);

        if (product == null)
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        if (await productRepository.CodeExistsAsync(request.Code, request.Id, cancellationToken))
            return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        if (request.OwnerUserId.HasValue && !await userRepository.AnyAsync(
                x => x.Id == request.OwnerUserId.Value, cancellationToken))
            return AppResponse.Fail(MessageConstants.User.NotFound);

        await unitOfWork.ExecuteInTransactionAsync(ct =>
        {
            // PUT replaces editable fields, including clearing nullable values.
            // Explicit assignment also keeps server-managed audit fields unchanged.
            product.Code = request.Code;
            product.Name = request.Name;
            product.Description = request.Description;
            product.Status = request.Status;
            product.PricingModel = request.PricingModel;
            product.OwnerUserId = request.OwnerUserId;
            product.DemoUrl = request.DemoUrl;
            return productRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(MessageConstants.Product.UpdatedSuccessfully);
    }
}
