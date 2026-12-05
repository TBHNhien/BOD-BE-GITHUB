using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CompanyExpenseCategories.Commands.CreateCompanyExpenseCategory;
using Application.Handlers.CompanyExpenseCategories.Commands.UpdateCompanyExpenseCategory;
using Application.Handlers.CompanyExpenseCategories.Commands.DeleteCompanyExpenseCategory;
using Application.Handlers.CompanyExpenseCategories.DTOs;
using Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategories;
using Application.Handlers.CompanyExpenseCategories.Queries.GetCompanyExpenseCategoryDetails;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CompanyExpenseCategoryEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/company-expense-categories")
            .WithTags("Company Expense Categories")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetCategoriesAsync)
            .RequireAuthorization(Permissions.CompanyExpenseCategory.ReadAll)
            .WithName("CompanyExpenseCategory.GetCategories")
            .WithSummary("List expense categories for management or dropdowns")
            .WithDescription("Returns all non-deleted categories ordered by sortOrder, name and ID. Use isActive=true for new expense options. No expense entries are created.")
            .Produces<AppResponse<List<CompanyExpenseCategoryResponse>>>()
            .ProducesValidationProblem();
        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.CompanyExpenseCategory.Read)
            .WithName("CompanyExpenseCategory.GetDetails")
            .Produces<AppResponse<CompanyExpenseCategoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.CompanyExpenseCategory.Create)
            .WithName("CompanyExpenseCategory.Create")
            .WithSummary("Create a shared expense category")
            .WithDescription("Generates an immutable code from the name. Applies to all periods without creating monthly entries.")
            .Produces<AppResponse<CompanyExpenseCategoryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);
        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.CompanyExpenseCategory.Update)
            .WithName("CompanyExpenseCategory.Update")
            .WithSummary("Replace category name, display order and active status")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.CompanyExpenseCategory.Delete)
            .WithName("CompanyExpenseCategory.Delete")
            .WithSummary("Soft-delete a category while retaining historical expenses")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);
        return endpoint;
    }

    private static async Task<IResult> GetCategoriesAsync(IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] string? q = null, [FromQuery] bool? isActive = null) =>
        (await mediator.Send(new GetCompanyExpenseCategoriesQuery(q, isActive), cancellationToken)).ToResult();

    private static async Task<IResult> GetDetailsAsync([FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetCompanyExpenseCategoryDetailsQuery(id), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync([FromBody] CreateCompanyExpenseCategoryCommand request,
        IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync([FromRoute] ulong id, [FromBody] UpdateCompanyExpenseCategoryCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync([FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteCompanyExpenseCategoryCommand { Id = id }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try { return await next(context); }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_company_expense_categories_code" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
    }
}
