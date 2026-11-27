using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductAiModel;

public class UpdateProductAiModelCommandHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository
) : IRequestHandler<UpdateProductAiModelCommand, AppResponse<ProductAiModelResponse>>
{
    public async Task<AppResponse<ProductAiModelResponse>> Handle(
        UpdateProductAiModelCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var entity = await aiModelRepository.FirstOrDefaultAsync(
            predicate: m => m.ProductId == request.ProductId && m.Id == request.AiModelId,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (entity == null)
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        if (await aiModelRepository.AnyAsync(
                m => m.ProductId == request.ProductId &&
                     m.Id != entity.Id &&
                     m.Provider == request.Provider &&
                     m.ModelName == request.ModelName,
                cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        if (request.ExternalKey != null &&
            await aiModelRepository.AnyAsync(
                m => m.Id != entity.Id && m.ExternalKey == request.ExternalKey,
                cancellationToken))
            return AppResponse<ProductAiModelResponse>.Fail(
                MessageConstants.ProductAiModel.ExternalKeyAlreadyExists, statusCode: HttpStatusCode.Conflict);

        entity.Name = request.Name;
        entity.Provider = request.Provider;
        entity.ModelName = request.ModelName;
        entity.ExternalKey = request.ExternalKey;
        entity.Status = request.Status;
        entity.Description = request.Description;
        entity.InputPricePerMillion = request.InputPricePerMillion;
        entity.CachedInputPricePerMillion = request.CachedInputPricePerMillion;
        entity.OutputPricePerMillion = request.OutputPricePerMillion;
        entity.Currency = request.Currency;
        entity.ExtraSettings = request.ExtraSettings;

        await aiModelRepository.SaveChangesAsync(cancellationToken);

        var updated = await aiModelRepository.GetDetailsWithSummaryAsync(
            request.ProductId, entity.Id, null, null, cancellationToken);

        return AppResponse<ProductAiModelResponse>.Success(
            updated ?? ProductAiModelResponse.FromEntity(entity),
            MessageConstants.ProductAiModel.UpdatedSuccessfully);
    }
}
