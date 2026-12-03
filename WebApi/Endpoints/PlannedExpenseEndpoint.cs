using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.PlannedExpenses.Commands.CreatePlannedExpense;
using Application.Handlers.PlannedExpenses.Commands.DecidePlannedExpense;
using Application.Handlers.PlannedExpenses.Commands.DeletePlannedExpense;
using Application.Handlers.PlannedExpenses.Commands.UpdatePlannedExpense;
using Application.Handlers.PlannedExpenses.DTOs;
using Application.Handlers.PlannedExpenses.Queries.GetPlannedExpenses;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class PlannedExpenseEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/planned-expenses")
            .WithTags("Planned Expenses")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetPlannedExpensesAsync)
            .RequireAuthorization(Permissions.PlannedExpense.ReadAll)
            .WithName("PlannedExpense.GetPlannedExpenses")
            .WithSummary("List planned expenses")
            .WithDescription("Filter by an inclusive due-date range, approval status or category. Ordered by due date.")
            .Produces<AppResponse<List<PlannedExpenseResponse>>>()
            .ProducesValidationProblem();

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.PlannedExpense.Create)
            .WithName("PlannedExpense.Create")
            .WithSummary("Create a planned expense awaiting approval")
            .Produces<AppResponse<PlannedExpenseResponse>>()
            .ProducesValidationProblem();

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.PlannedExpense.Update)
            .WithName("PlannedExpense.Update")
            .WithSummary("Replace a planned expense")
            .WithDescription("Changing the amount, category or due date of a decided expense returns it to PENDING.")
            .Produces<AppResponse<PlannedExpenseResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.PlannedExpense.Delete)
            .WithName("PlannedExpense.Delete")
            .WithSummary("Soft-delete a planned expense")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/approve", ApproveAsync)
            .RequireAuthorization(Permissions.PlannedExpense.Approve)
            .WithName("PlannedExpense.Approve")
            .WithSummary("Approve a planned expense")
            .Produces<AppResponse<PlannedExpenseResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/reject", RejectAsync)
            .RequireAuthorization(Permissions.PlannedExpense.Approve)
            .WithName("PlannedExpense.Reject")
            .WithSummary("Reject a planned expense")
            .Produces<AppResponse<PlannedExpenseResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetPlannedExpensesAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null,
        [FromQuery] PlannedExpenseApprovalStatus? status = null, [FromQuery] ulong? categoryId = null) =>
        (await mediator.Send(new GetPlannedExpensesQuery(from, to, status, categoryId), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreatePlannedExpenseCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id, [FromBody] UpdatePlannedExpenseCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeletePlannedExpenseCommand { Id = id }, cancellationToken)).ToResult();

    private static async Task<IResult> ApproveAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DecidePlannedExpenseCommand { Id = id, Approved = true }, cancellationToken)).ToResult();

    private static async Task<IResult> RejectAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DecidePlannedExpenseCommand { Id = id, Approved = false }, cancellationToken)).ToResult();
}
