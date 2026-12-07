using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AccountingDocumentCategories.Commands.CreateAccountingDocumentCategory;
using Application.Handlers.AccountingDocumentCategories.Commands.DeleteAccountingDocumentCategory;
using Application.Handlers.AccountingDocumentCategories.Commands.UpdateAccountingDocumentCategory;
using Application.Handlers.AccountingDocumentCategories.DTOs;
using Application.Handlers.AccountingDocumentCategories.Queries.GetAccountingDocumentCategories;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AccountingDocumentCategoryEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/accounting-document-categories")
            .WithTags("Accounting Document Categories")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetCategoriesAsync)
            .RequireAuthorization(Permissions.AccountingDocument.ReadAll)
            .WithName("AccountingDocumentCategory.GetCategories")
            .WithSummary("List accounting document categories")
            .WithDescription("Returns all non-deleted accounting document categories ordered by sortOrder, name and ID.")
            .Produces<AppResponse<List<AccountingDocumentCategoryResponse>>>()
            .ProducesValidationProblem();

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Create)
            .WithName("AccountingDocumentCategory.Create")
            .WithSummary("Create an accounting document category")
            .Produces<AppResponse<AccountingDocumentCategoryResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Update)
            .WithName("AccountingDocumentCategory.Update")
            .WithSummary("Update an accounting document category")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Delete)
            .WithName("AccountingDocumentCategory.Delete")
            .WithSummary("Soft-delete an accounting document category")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetCategoriesAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null) =>
        (await mediator.Send(new GetAccountingDocumentCategoriesQuery(q, isActive), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateAccountingDocumentCategoryCommand request,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateAccountingDocumentCategoryCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteAccountingDocumentCategoryCommand { Id = id }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_accounting_document_categories_code" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
    }
}
