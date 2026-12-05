using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CompanyExpenses.Commands.CreateCompanyExpense;
using Application.Handlers.CompanyExpenses.Commands.DeleteCompanyExpense;
using Application.Handlers.CompanyExpenses.Commands.UpdateCompanyExpense;
using Application.Handlers.CompanyExpenses.DTOs;
using Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseDetails;
using Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenses;
using Application.Handlers.CompanyExpenses.Queries.GetCompanyExpenseSummary;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CompanyExpenseEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/company-expenses")
            .WithTags("Company Expenses")
            .RequireAuthorization()
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetCompanyExpensesAsync)
            .RequireAuthorization(Permissions.CompanyExpense.ReadAll)
            .WithName("CompanyExpense.GetCompanyExpenses")
            .WithSummary("List company expenses")
            .WithDescription("Filter by year, month or quarter, or use an inclusive date range. Filter also by period type, category, amount or notes. Sort by periodStart, amount or category.")
            .Produces<AppResponse<IPaginate<CompanyExpenseResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/summary", GetCompanyExpenseSummaryAsync)
            .RequireAuthorization(Permissions.CompanyExpense.ReadAll)
            .WithName("CompanyExpense.GetSummary")
            .WithSummary("Get company expense totals, categories and trends")
            .WithDescription("Apply the same filters as the list. Yearly entries contribute only when the entire year is in the date window. Monthly trends show monthly entries. Totals are null when no amount has been entered.")
            .Produces<AppResponse<CompanyExpenseSummaryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/{id}", GetCompanyExpenseDetailsAsync)
            .RequireAuthorization(Permissions.CompanyExpense.Read)
            .WithName("CompanyExpense.GetDetails")
            .WithSummary("Get a company expense")
            .Produces<AppResponse<CompanyExpenseResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPost("", CreateCompanyExpenseAsync)
            .RequireAuthorization(Permissions.CompanyExpense.Create)
            .WithName("CompanyExpense.Create")
            .WithSummary("Create a company expense")
            .Produces<AppResponse<CompanyExpenseResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapPut("/{id}", UpdateCompanyExpenseAsync)
            .RequireAuthorization(Permissions.CompanyExpense.Update)
            .WithName("CompanyExpense.Update")
            .WithSummary("Replace a company expense")
            .WithDescription("Supply the period type, period start and categoryId. Null or omitted amount and notes are cleared. Existing entries retain access to inactive or deleted categories.")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapDelete("/{id}", DeleteCompanyExpenseAsync)
            .RequireAuthorization(Permissions.CompanyExpense.Delete)
            .WithName("CompanyExpense.Delete")
            .WithSummary("Soft-delete a company expense")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        return endpoint;
    }

    private static async Task<IResult> GetCompanyExpensesAsync(
        [AsParameters] CompanyExpenseFilter filter,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "periodStart",
        [FromQuery] string sortDir = "desc") =>
        (await mediator.Send(new GetCompanyExpensesQuery
        {
            Filter = filter,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken)).ToResult();

    private static async Task<IResult> GetCompanyExpenseSummaryAsync(
        [AsParameters] CompanyExpenseFilter filter, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetCompanyExpenseSummaryQuery(filter), cancellationToken)).ToResult();

    private static async Task<IResult> GetCompanyExpenseDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetCompanyExpenseDetailsQuery(id), cancellationToken)).ToResult();

    private static async Task<IResult> CreateCompanyExpenseAsync(
        [FromBody] CreateCompanyExpenseCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateCompanyExpenseAsync(
        [FromRoute] ulong id, [FromBody] UpdateCompanyExpenseCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteCompanyExpenseAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteCompanyExpenseCommand { Id = id }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_company_expenses_period_type_period_start_category_id" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
    }
}
