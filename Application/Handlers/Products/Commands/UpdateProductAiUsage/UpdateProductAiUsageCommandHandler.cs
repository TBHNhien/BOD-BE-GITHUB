using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductAiUsage;

public class UpdateProductAiUsageCommandHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository,
    IProductAiUsageRepository aiUsageRepository
) : IRequestHandler<UpdateProductAiUsageCommand, AppResponse<ProductAiUsageResponse>>
{
    public async Task<AppResponse<ProductAiUsageResponse>> Handle(
        UpdateProductAiUsageCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var usage = await aiUsageRepository.FirstOrDefaultAsync(
            predicate: u => u.Id == request.UsageId &&
                            u.ProductAiModel.ProductId == request.ProductId &&
                            u.ProductAiModel.DeletedAt == null,
            asNoTracking: false,
            cancellationToken: cancellationToken);

        if (usage == null)
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.ProductAiUsage.NotFound, statusCode: HttpStatusCode.NotFound);

        var aiModel = await aiModelRepository.FirstOrDefaultAsync(
            predicate: m => m.ProductId == request.ProductId && m.Id == request.ProductAiModelId,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (aiModel == null)
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        if (await aiUsageRepository.AnyAsync(
                u => u.Id != usage.Id &&
                     u.ProductAiModelId == request.ProductAiModelId &&
                     u.UsageDate == request.UsageDate &&
                     u.TaskName == request.TaskName,
                cancellationToken))
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.ProductAiUsage.AlreadyExists, statusCode: HttpStatusCode.Conflict);

        var resolvedCosts = ProductAiValidationRules.ResolveUsageCosts(
            request.Cost,
            request.InputTokens,
            request.CachedInputTokens,
            request.OutputTokens,
            aiModel);

        usage.ProductAiModelId = request.ProductAiModelId;
        usage.UsageDate = request.UsageDate;
        usage.TaskName = request.TaskName;
        usage.RequestCount = request.RequestCount;
        usage.ErrorCount = request.ErrorCount;
        usage.InputTokens = request.InputTokens;
        usage.CachedInputTokens = request.CachedInputTokens;
        usage.OutputTokens = request.OutputTokens;
        usage.InputCost = resolvedCosts.InputCost;
        usage.CachedInputCost = resolvedCosts.CachedInputCost;
        usage.OutputCost = resolvedCosts.OutputCost;
        usage.Cost = resolvedCosts.TotalCost;
        usage.Currency = request.Currency ?? aiModel.Currency;
        usage.Notes = request.Notes;

        await aiUsageRepository.SaveChangesAsync(cancellationToken);

        return AppResponse<ProductAiUsageResponse>.Success(
            ProductAiUsageResponse.FromEntities(usage, aiModel),
            MessageConstants.ProductAiUsage.UpdatedSuccessfully);
    }
}
