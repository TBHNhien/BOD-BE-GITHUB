using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProductAiModel;

public class CreateProductAiModelCommandHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<CreateProductAiModelCommand, AppResponse<ProductAiModelResponse>>
{
    public async Task<AppResponse<ProductAiModelResponse>> Handle(
        CreateProductAiModelCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        if (await aiModelRepository.AnyAsync(
                m => m.ProductId == request.ProductId &&
                     m.Provider == request.Provider &&
                     m.ModelName == request.ModelName,
                cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        if (request.ExternalKey != null &&
            await aiModelRepository.AnyAsync(m => m.ExternalKey == request.ExternalKey, cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.ExternalKeyAlreadyExists, statusCode: HttpStatusCode.Conflict);

        var entity = new ProductAiModel
        {
            ProductId = request.ProductId,
            Name = request.Name,
            Provider = request.Provider,
            ModelName = request.ModelName,
            ExternalKey = request.ExternalKey,
            Status = request.Status,
            Description = request.Description,
            InputPricePerMillion = request.InputPricePerMillion,
            CachedInputPricePerMillion = request.CachedInputPricePerMillion,
            OutputPricePerMillion = request.OutputPricePerMillion,
            Currency = request.Currency,
            ExtraSettings = request.ExtraSettings
        };

        aiModelRepository.Add(entity);
        await aiModelRepository.SaveChangesAsync(cancellationToken);

        return AppResponse<ProductAiModelResponse>.Success(
            ProductAiModelResponse.FromEntity(entity),
            MessageConstants.ProductAiModel.CreatedSuccessfully);
    }
}
