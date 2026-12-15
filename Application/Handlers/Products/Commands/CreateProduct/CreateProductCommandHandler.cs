using System.Net;
using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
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
) : IRequestHandler<CreateProductCommand, AppResponse<ProductResponse>>
{
    public async Task<AppResponse<ProductResponse>> Handle(
        CreateProductCommand request,
        CancellationToken cancellationToken)
    {
        ulong? createdProductId = null;

        var writeResult = await unitOfWork.ExecuteWithCodeRetryAsync<Product, AppResponse>(async ct =>
        {
            createdProductId = null;

            if (request.OwnerUserId.HasValue && !await userRepository.AnyAsync(
                    x => x.Id == request.OwnerUserId.Value, ct))
                return AppResponse.Fail(MessageConstants.User.NotFound);

            if (request.IndustryIds is { Length: > 0 } ids &&
                await productRepository.CountIndustriesAsync(ids, ct) != ids.Length)
                return AppResponse.Fail(MessageConstants.Product.IndustryNotFound);

            string? code;
            if (request.Code != null)
            {
                if (await productRepository.CodeExistsAsync(request.Code, ct))
                    return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);
                code = request.Code;
            }
            else
            {
                code = await EntityCodeGenerator.GenerateAsync(request.Name, "PRODUCT", productRepository.CodeExistsAsync, ct);
                if (code == null)
                    return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict);
            }

            var product = request.Adapt<Product>();
            product.Code = code;

            var partnerRequests = BuildMergedPartnerRequests(request);
            if (partnerRequests.Length > 0 &&
                !await productRepository.SyncPartnerLinksAsync(product, partnerRequests, ct))
                return AppResponse.Fail(MessageConstants.Partner.NotFound);

            product.ProductIndustries = (request.IndustryIds ?? [])
                .Select(id => new ProductIndustry { IndustryId = id }).ToList();
            productRepository.Add(product);
            await productRepository.SaveChangesAsync(ct);

            createdProductId = product.Id;
            return AppResponse.Success(MessageConstants.Product.CreatedSuccessfully);
        }, cancellationToken: cancellationToken);

        if (!writeResult.Result || !createdProductId.HasValue)
            return AppResponse<ProductResponse>.Fail(
                writeResult.Message,
                statusCode: (HttpStatusCode)writeResult.StatusCode);

        var created = await productRepository.FirstOrDefaultAsync<ProductResponse>(
            predicate: x => x.Id == createdProductId.Value,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        return AppResponse<ProductResponse>.Success(
            created!,
            MessageConstants.Product.CreatedSuccessfully);
    }

    private static ProductPartnerLinkRequest[] BuildMergedPartnerRequests(CreateProductCommand request)
    {
        var list = new List<ProductPartnerLinkRequest>();

        if (request.Partners is { Length: > 0 })
            list.AddRange(request.Partners);

        if (request.PartnerIds is { Length: > 0 })
        {
            var existingPairs = list
                .Select(p => (p.PartnerId, p.RelationType))
                .ToHashSet();

            foreach (var partnerId in request.PartnerIds)
            {
                if (existingPairs.Add((partnerId, "PARTNER")))
                {
                    list.Add(new ProductPartnerLinkRequest
                    {
                        PartnerId = partnerId,
                        RelationType = "PARTNER"
                    });
                }
            }
        }

        return list.ToArray();
    }
}
