using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProduct;

public class UpdateProductCommandHandler(
    IProductRepository productRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork
) : IRequestHandler<UpdateProductCommand, AppResponse>
{
    public Task<AppResponse> Handle(UpdateProductCommand request, CancellationToken cancellationToken)
    {
        return unitOfWork.ExecuteInTransactionAsync(async ct =>
        {
            var product = await productRepository.GetForUpdateAsync(request.Id, request.IndustryIdsSpecified, ct);

            if (product == null)
                return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

            if (request.OwnerUserId.HasValue && !await userRepository.AnyAsync(
                    x => x.Id == request.OwnerUserId.Value, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await productRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Product.IndustryNotFound);

            if (request.Partners != null &&
                !await productRepository.SyncPartnerLinksAsync(product, request.Partners, ct))
                return AppResponse.Fail(MessageConstants.Partner.NotFound);

            if (request.Code != null && !string.Equals(request.Code, product.Code, StringComparison.Ordinal))
            {
                if (await productRepository.CodeExistsAsync(request.Code, ct))
                    return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);
                product.Code = request.Code;
            }

            // PUT replaces editable fields, including clearing nullable values.
            // Explicit assignment also keeps server-managed audit fields unchanged.
            product.Name = request.Name;
            product.Description = request.Description;
            product.Status = request.Status;
            product.PricingModel = request.PricingModel;
            product.OwnerUserId = request.OwnerUserId;
            product.DemoUrl = request.DemoUrl;

            var effectiveInitialCost = request.InitialCostSpecified ? request.InitialCost : product.InitialCost;
            var effectiveInitialCostDate = request.InitialCostDateSpecified ? request.InitialCostDate : product.InitialCostDate;
            if (effectiveInitialCost.HasValue && !effectiveInitialCostDate.HasValue)
                return AppResponse.Fail("initialCostDate is required when initialCost is provided.");

            if (request.InitialCostSpecified)
                product.InitialCost = request.InitialCost;
            if (request.InitialCostDateSpecified)
                product.InitialCostDate = request.InitialCostDate;
            else if (request.InitialCostSpecified && !request.InitialCost.HasValue)
                product.InitialCostDate = null;
            if (request.InitialCostNoteSpecified)
                product.InitialCostNote = request.InitialCostNote;

            if (request.IndustryIds != null)
            {
                var requestedIds = request.IndustryIds.ToHashSet();
                var currentIds = product.ProductIndustries.Select(link => link.IndustryId).ToHashSet();
                productRepository.RemoveIndustryLinks(
                    product.ProductIndustries.Where(link => !requestedIds.Contains(link.IndustryId)).ToList());
                foreach (var id in requestedIds.Except(currentIds))
                    product.ProductIndustries.Add(new ProductIndustry { ProductId = product.Id, IndustryId = id });
            }
            productRepository.MarkUpdated(product);

            return AppResponse.Success(MessageConstants.Product.UpdatedSuccessfully);
        }, cancellationToken: cancellationToken);
    }
}
