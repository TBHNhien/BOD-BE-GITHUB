using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasCategories.Commands.CreateSaasCategory;
using Application.Handlers.SaasCategories.Commands.DeleteSaasCategory;
using Application.Handlers.SaasCategories.Commands.UpdateSaasCategory;
using Application.Handlers.SaasCategories.DTOs;
using Application.Handlers.SaasCategories.Queries.GetSaasCategories;
using Application.Handlers.SaasCategories.Queries.GetSaasCategoryDetails;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class SaasCategoryEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/saas-categories")
            .WithTags("SaaS Categories")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetCategoriesAsync)
            .RequireAuthorization(Permissions.SaasCategory.ReadAll)
            .WithName("SaasCategory.GetCategories")
            .WithSummary("List SaaS packages for management or dropdowns")
            .WithDescription("Returns all non-deleted SaaS packages ordered by sortOrder, name and ID. Filter by productId and isActive=true for product-specific plan dropdowns.")
            .Produces<AppResponse<List<SaasCategoryResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.SaasCategory.Read)
            .WithName("SaasCategory.GetDetails")
            .WithSummary("Get SaaS category details")
            .Produces<AppResponse<SaasCategoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.SaasCategory.Create)
            .WithName("SaasCategory.Create")
            .WithSummary("Create a SaaS category")
            .WithDescription("Uses code when provided (must be unique, max 100 chars); otherwise generates a code from the name.")
            .Produces<AppResponse<SaasCategoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.SaasCategory.Update)
            .WithName("SaasCategory.Update")
            .WithSummary("Update SaaS category code, name, description, pricing, display order and active status")
            .WithDescription("Provide code to update it (must be unique, max 100 chars), or omit/null to keep the existing code.")
            .Produces<AppResponse<SaasCategoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.SaasCategory.Delete)
            .WithName("SaasCategory.Delete")
            .WithSummary("Soft-delete a SaaS category while retaining historical subscriptions")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetCategoriesAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] ulong? productId = null) =>
        (await mediator.Send(new GetSaasCategoriesQuery(q, isActive, productId), cancellationToken)).ToResult();

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetSaasCategoryDetailsQuery(id), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateSaasCategoryCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id, [FromBody] UpdateSaasCategoryCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteSaasCategoryCommand { Id = id }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try { return await next(context); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_saas_categories_code" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_saas_categories_products_product_id" })
        {
            return AppResponse.Fail(MessageConstants.Product.NotFound).ToResult();
        }
    }
}
