using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProductAiUsage;

public class CreateProductAiUsageCommandHandler(
    IProductRepository productRepository,
    IProductAiModelRepository aiModelRepository,
    IProductAiUsageRepository aiUsageRepository
) : IRequestHandler<CreateProductAiUsageCommand, AppResponse<ProductAiUsageResponse>>
{
    public async Task<AppResponse<ProductAiUsageResponse>> Handle(
        CreateProductAiUsageCommand request,
        CancellationToken cancellationToken)
    {
        if (!await productRepository.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var aiModel = await aiModelRepository.FirstOrDefaultAsync(
            predicate: m => m.ProductId == request.ProductId && m.Id == request.ProductAiModelId,
            asNoTracking: true,
            cancellationToken: cancellationToken);

        if (aiModel == null)
            return AppResponse<ProductAiUsageResponse>.Fail(
                MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound);

        if (await aiUsageRepository.AnyAsync(
                u => u.ProductAiModelId == request.ProductAiModelId &&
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

        var usage = new ProductAiUsage
        {
            ProductAiModelId = request.ProductAiModelId,
            UsageDate = request.UsageDate,
            TaskName = request.TaskName,
            RequestCount = request.RequestCount,
            ErrorCount = request.ErrorCount,
            InputTokens = request.InputTokens,
            CachedInputTokens = request.CachedInputTokens,
            OutputTokens = request.OutputTokens,
            InputCost = resolvedCosts.InputCost,
            CachedInputCost = resolvedCosts.CachedInputCost,
            OutputCost = resolvedCosts.OutputCost,
            Cost = resolvedCosts.TotalCost,
            Currency = request.Currency ?? aiModel.Currency,
            Notes = request.Notes
        };

        aiUsageRepository.Add(usage);
        await aiUsageRepository.SaveChangesAsync(cancellationToken);

        return AppResponse<ProductAiUsageResponse>.Success(
            ProductAiUsageResponse.FromEntities(usage, aiModel),
            MessageConstants.ProductAiUsage.CreatedSuccessfully);
    }
}
