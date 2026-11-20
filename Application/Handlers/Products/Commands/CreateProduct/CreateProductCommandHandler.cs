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
    public Task<AppResponse> Handle(CreateProductCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            if (await productRepository.CodeExistsAsync(request.Code, cancellationToken: ct))
                return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);

            if (request.OwnerUserId.HasValue && !await userRepository.AnyAsync(
                    x => x.Id == request.OwnerUserId.Value, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await productRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Product.IndustryNotFound);

            var product = request.Adapt<Product>();
            if (request.Partners != null &&
                !await productRepository.SyncPartnerLinksAsync(product, request.Partners, ct))
                return AppResponse.Fail(MessageConstants.Partner.NotFound);

            product.ProductIndustries = (request.IndustryIds ?? [])
                .Select(id => new ProductIndustry { IndustryId = id }).ToList();
            productRepository.Add(product);

            return AppResponse.Success(MessageConstants.Product.CreatedSuccessfully);
        }, cancellationToken: cancellationToken);
    }
}
