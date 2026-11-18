using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using Mapster;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProduct;

public class CreateProductCommandHandler(
    IProductRepository productRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<CreateProductCommand, AppResponse>
{
    public async Task<AppResponse> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        if (await productRepository.CodeExistsAsync(request.Code, cancellationToken: cancellationToken))
            return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        if (request.OwnerUserId.HasValue && !await userRepository.AnyAsync(
                x => x.Id == request.OwnerUserId.Value, cancellationToken))
            return AppResponse.Fail(MessageConstants.User.NotFound);

        var product = request.Adapt<Product>();
        await unitOfWork.ExecuteInTransactionAsync(ct =>
        {
            productRepository.Add(product);
            return productRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return AppResponse.Success(MessageConstants.Product.CreatedSuccessfully);
    }
}
