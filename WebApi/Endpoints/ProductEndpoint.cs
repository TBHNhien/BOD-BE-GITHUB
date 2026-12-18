using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.Commands.CreateProduct;
using Application.Handlers.Products.Commands.DeleteProduct;
using Application.Handlers.Products.Commands.UpdateProduct;
using Application.Handlers.Products.Commands.UpdateProductPartners;
using Application.Handlers.Products.DTOs;
using Application.Handlers.Products.Queries.GetProductAnalytics;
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

public partial class ProductEndpoint : IEndpoint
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
            .WithSummary("Get chart-ready business analytics for the product portfolio")
            .WithDescription("Return business KPIs, filtered products with contract revenue, linked projects, partners and industries, and breakdowns by status and industry.")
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
            .WithDescription("Uses code when provided (must be unique, max 100 chars); otherwise the server generates the code from the name (up to 10 characters). Link partners immediately via partners ([{ partnerId, relationType, notes }]) or partnerIds ([id...], defaults relationType to PARTNER).")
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
            .WithDescription("Name and status are required. Provide code to update it (must be unique, max 100 chars), or omit/null to keep the existing code. Null or omitted optional scalar fields are cleared. Omit industryIds or partners to keep its links. An empty array clears the links. Null is invalid for these arrays.")
            .Accepts<UpdateProductCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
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

        group.MapDelete("/{id}", DeleteProductAsync)
            .RequireAuthorization(Permissions.Product.Delete)
            .WithName("Product.Delete")
            .WithSummary("Soft-delete product")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        MapProductDocumentRoutes(group);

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
    }
}
