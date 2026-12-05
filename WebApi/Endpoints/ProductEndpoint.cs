using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.Commands.CreateProduct;
using Application.Handlers.Products.Commands.CreateProductAiModel;
using Application.Handlers.Products.Commands.CreateProductAiUsage;
using Application.Handlers.Products.Commands.DeleteProduct;
using Application.Handlers.Products.Commands.DeleteProductAiModel;
using Application.Handlers.Products.Commands.DeleteProductAiUsage;
using Application.Handlers.Products.Commands.UpdateProduct;
using Application.Handlers.Products.Commands.UpdateProductAiModel;
using Application.Handlers.Products.Commands.UpdateProductAiUsage;
using Application.Handlers.Products.Commands.UpdateProductPartners;
using Application.Handlers.Products.DTOs;
using Application.Handlers.Products.Queries.GetProductAiModelDetails;
using Application.Handlers.Products.Queries.GetProductAiModels;
using Application.Handlers.Products.Queries.GetProductAiUsages;
using Application.Handlers.Products.Queries.GetProductAnalytics;
using Application.Handlers.Products.Queries.GetProductDetailAiAnalytics;
using Application.Handlers.Products.Queries.GetProductDetails;
using Application.Handlers.Products.Queries.GetProductLookups;
using Application.Handlers.Products.Queries.GetProductPartners;
using Application.Handlers.Products.Queries.GetProducts;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class ProductEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/products")
            .RequireAuthorization()
            .WithTags("Products")
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetProductsAsync)
            .RequireAuthorization(Permissions.Product.ReadAll)
            .WithName("Product.GetProducts")
            .WithSummary("Get products")
            .WithDescription("Get paged products with industries and partners. Search code, name and description; filter by status, pricing model, owner and industryId.")
            .Produces<AppResponse<IPaginate<ProductResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/lookups", GetProductLookupsAsync)
            .RequireAuthorization(Permissions.Product.ReadAll)
            .WithName("Product.GetLookups")
            .WithSummary("Get product form options (owners, industries, partners)")
            .Produces<AppResponse<ProductLookupsResponse>>()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/analytics", GetProductAnalyticsAsync)
            .RequireAuthorization(Permissions.Product.ReadAll)
            .WithName("Product.GetAnalytics")
            .WithSummary("Get chart-ready product portfolio and AI analytics")
            .WithDescription("Return summary KPIs, full filtered product comparison items (business revenue, projects, partners, industries and AI metrics), time-series AI trend by product, status/industry/model distributions and top AI tasks.")
            .Produces<AppResponse<ProductAnalyticsResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}", GetProductDetailsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetDetails")
            .WithSummary("Get product details")
            .Produces<AppResponse<ProductResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("", CreateProductAsync)
            .RequireAuthorization(Permissions.Product.Create)
            .WithName("Product.Create")
            .WithSummary("Create product with optional industry and partner links")
            .WithDescription("The server generates the code from the name (up to 10 characters). Link partners immediately via partners ([{ partnerId, relationType, notes }]) or partnerIds ([id...], defaults relationType to PARTNER).")
            .Accepts<CreateProductCommand>("application/json")
            .Produces<AppResponse<ProductResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id}", UpdateProductAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.Update")
            .WithSummary("Replace product")
            .WithDescription("Name and status are required. The code stays fixed. Null or omitted optional scalar fields are cleared. Omit industryIds or partners to keep its links. An empty array clears the links. Null is invalid for these arrays.")
            .Accepts<UpdateProductCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}/partners", GetProductPartnersAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetPartners")
            .WithSummary("Get links to product partners")
            .Produces<AppResponse<List<ProductPartnerResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id}/partners", UpdateProductPartnersAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.UpdatePartners")
            .WithSummary("Replace links to product partners")
            .WithDescription("Send all links to retain. An empty items array clears links. Missing or null items is invalid.")
            .Accepts<UpdateProductPartnersCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}/ai-models", GetProductAiModelsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetAiModels")
            .WithSummary("Get AI models of a product")
            .WithDescription("Return AI models registered under the product along with aggregated usage totals, optionally filtered by status and date range.")
            .Produces<AppResponse<List<ProductAiModelResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}/ai-analytics", GetProductDetailAiAnalyticsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetDetailAiAnalytics")
            .WithSummary("Get executive AI analytics charts for a product")
            .WithDescription("Return time-filtered KPIs, 3-tier token & cost breakdown (Input, Cached Input, Output), per-model cost breakdown, per-task breakdown, and daily/monthly trend for the product's AI tab.")
            .Produces<AppResponse<ProductDetailAiAnalyticsResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}/ai-models/{aiModelId}", GetProductAiModelDetailsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetAiModelDetails")
            .WithSummary("Get details of a product AI model")
            .Produces<AppResponse<ProductAiModelResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/{id}/ai-models", CreateProductAiModelAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.CreateAiModel")
            .WithSummary("Register an AI model for a product")
            .Accepts<CreateProductAiModelCommand>("application/json")
            .Produces<AppResponse<ProductAiModelResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id}/ai-models/{aiModelId}", UpdateProductAiModelAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.UpdateAiModel")
            .WithSummary("Update a product AI model")
            .Accepts<UpdateProductAiModelCommand>("application/json")
            .Produces<AppResponse<ProductAiModelResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id}/ai-models/{aiModelId}", DeleteProductAiModelAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.DeleteAiModel")
            .WithSummary("Soft-delete a product AI model")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}/ai-usages", GetProductAiUsagesAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetAiUsages")
            .WithSummary("Get paged AI usage records of a product")
            .WithDescription("Filter by aiModelId, search text (task name, model name, notes), and usage date range.")
            .Produces<AppResponse<IPaginate<ProductAiUsageResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("/{id}/ai-usages", CreateProductAiUsageAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.CreateAiUsage")
            .WithSummary("Record daily AI task usage for a product")
            .WithDescription("Omit cost to auto-calculate from the model's input/output unit prices per million tokens when configured.")
            .Accepts<CreateProductAiUsageCommand>("application/json")
            .Produces<AppResponse<ProductAiUsageResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id}/ai-usages/{usageId}", UpdateProductAiUsageAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.UpdateAiUsage")
            .WithSummary("Update a daily AI task usage record")
            .Accepts<UpdateProductAiUsageCommand>("application/json")
            .Produces<AppResponse<ProductAiUsageResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id}/ai-usages/{usageId}", DeleteProductAiUsageAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.DeleteAiUsage")
            .WithSummary("Delete a daily AI task usage record")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id}", DeleteProductAsync)
            .RequireAuthorization(Permissions.Product.Delete)
            .WithName("Product.Delete")
            .WithSummary("Soft-delete product")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static async Task<IResult> GetProductsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? pricingModel = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetProductsQuery
        {
            Search = search,
            Status = status,
            PricingModel = pricingModel,
            OwnerUserId = ownerUserId,
            IndustryId = industryId,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProductLookupsAsync(
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new GetProductLookupsQuery(), cancellationToken)).ToResult();

    private static async Task<IResult> GetProductAnalyticsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] DashboardPeriodType? periodType = null,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null,
        [FromQuery] int? month = null,
        [FromQuery] DateOnly? specificDay = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        [FromQuery] string? pricingModel = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? industryId = null) =>
        (await mediator.Send(new GetProductAnalyticsQuery
        {
            PeriodType = periodType,
            Year = year,
            Quarter = quarter,
            Month = month,
            SpecificDay = specificDay,
            FromDate = fromDate,
            ToDate = toDate,
            Search = search,
            Status = status,
            PricingModel = pricingModel,
            OwnerUserId = ownerUserId,
            IndustryId = industryId
        }, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProductDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProductAsync(
        [FromBody] CreateProductCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProductAsync(
        [FromRoute] ulong id, [FromBody] UpdateProductCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProductPartnersAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetProductPartnersQuery { Id = id }, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateProductPartnersAsync(
        [FromRoute] ulong id, [FromBody] UpdateProductPartnersCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> GetProductAiModelsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? status = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null) =>
        (await mediator.Send(new GetProductAiModelsQuery
        {
            ProductId = id,
            Status = status,
            FromDate = fromDate,
            ToDate = toDate
        }, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductDetailAiAnalyticsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] ulong? aiModelId = null,
        [FromQuery] DashboardPeriodType? periodType = null,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null,
        [FromQuery] int? month = null,
        [FromQuery] DateOnly? specificDay = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null) =>
        (await mediator.Send(new GetProductDetailAiAnalyticsQuery
        {
            ProductId = id,
            AiModelId = aiModelId,
            PeriodType = periodType,
            Year = year,
            Quarter = quarter,
            Month = month,
            SpecificDay = specificDay,
            FromDate = fromDate,
            ToDate = toDate
        }, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductAiModelDetailsAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong aiModelId,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null) =>
        (await mediator.Send(new GetProductAiModelDetailsQuery
        {
            ProductId = id,
            AiModelId = aiModelId,
            FromDate = fromDate,
            ToDate = toDate
        }, cancellationToken)).ToResult();

    private static async Task<IResult> CreateProductAiModelAsync(
        [FromRoute] ulong id,
        [FromBody] CreateProductAiModelCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdateProductAiModelAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong aiModelId,
        [FromBody] UpdateProductAiModelCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        request.AiModelId = aiModelId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteProductAiModelAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong aiModelId,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteProductAiModelCommand
        {
            ProductId = id,
            AiModelId = aiModelId
        }, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductAiUsagesAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] ulong? aiModelId = null,
        [FromQuery] string? search = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize) =>
        (await mediator.Send(new GetProductAiUsagesQuery
        {
            ProductId = id,
            AiModelId = aiModelId,
            Search = search,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize
        }, cancellationToken)).ToResult();

    private static async Task<IResult> CreateProductAiUsageAsync(
        [FromRoute] ulong id,
        [FromBody] CreateProductAiUsageCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdateProductAiUsageAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong usageId,
        [FromBody] UpdateProductAiUsageCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        request.UsageId = usageId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteProductAiUsageAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong usageId,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteProductAiUsageCommand
        {
            ProductId = id,
            UsageId = usageId
        }, cancellationToken)).ToResult();

    private static async Task<IResult> DeleteProductAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteProductCommand { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_products_code" })
        {
            // Return a conflict if code allocation exhausted its retries.
            return AppResponse.Fail(MessageConstants.Product.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_product_partners_partners_partner_id" })
        {
            return AppResponse.Fail(MessageConstants.Partner.NotFound).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_product_industries_industries_industry_id" })
        {
            return AppResponse.Fail(MessageConstants.Product.IndustryNotFound).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_products_application_user_owner_user_id" })
        {
            return AppResponse.Fail(MessageConstants.User.NotFound).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_product_ai_models_product_id_provider_model_name" })
        {
            return AppResponse.Fail(MessageConstants.ProductAiModel.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_product_ai_models_external_key" })
        {
            return AppResponse.Fail(MessageConstants.ProductAiModel.ExternalKeyAlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_product_ai_usages_product_ai_model_id_usage_date_task_name" })
        {
            return AppResponse.Fail(MessageConstants.ProductAiUsage.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_product_ai_models_products_product_id" })
        {
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_product_ai_usages_product_ai_models_product_ai_model_id" })
        {
            return AppResponse.Fail(MessageConstants.ProductAiModel.NotFound, statusCode: HttpStatusCode.NotFound).ToResult();
        }
    }
}
