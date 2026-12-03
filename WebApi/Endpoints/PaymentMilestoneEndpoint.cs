using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.PaymentMilestones.Commands.CreatePaymentMilestone;
using Application.Handlers.PaymentMilestones.Commands.DeletePaymentMilestone;
using Application.Handlers.PaymentMilestones.Commands.UpdatePaymentMilestone;
using Application.Handlers.PaymentMilestones.DTOs;
using Application.Handlers.PaymentMilestones.Queries.GetPaymentMilestones;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class PaymentMilestoneEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/payment-milestones")
            .WithTags("Payment Milestones")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetPaymentMilestonesAsync)
            .RequireAuthorization(Permissions.PaymentMilestone.ReadAll)
            .WithName("PaymentMilestone.GetPaymentMilestones")
            .WithSummary("List contract payment milestones")
            .WithDescription("Filter by an inclusive due-date range, status or project. Ordered by due date.")
            .Produces<AppResponse<List<PaymentMilestoneResponse>>>()
            .ProducesValidationProblem();

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.PaymentMilestone.Create)
            .WithName("PaymentMilestone.Create")
            .WithSummary("Create a payment milestone")
            .WithDescription("projectId is optional. projectName is always stored as entered. A PAID milestone needs paidDate, and paidAmount defaults to amount.")
            .Produces<AppResponse<PaymentMilestoneResponse>>()
            .ProducesValidationProblem();

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.PaymentMilestone.Update)
            .WithName("PaymentMilestone.Update")
            .WithSummary("Replace a payment milestone")
            .Produces<AppResponse<PaymentMilestoneResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.PaymentMilestone.Delete)
            .WithName("PaymentMilestone.Delete")
            .WithSummary("Soft-delete a payment milestone")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetPaymentMilestonesAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] DateOnly? from = null, [FromQuery] DateOnly? to = null,
        [FromQuery] PaymentMilestoneStatus? status = null, [FromQuery] ulong? projectId = null) =>
        (await mediator.Send(new GetPaymentMilestonesQuery(from, to, status, projectId), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreatePaymentMilestoneCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id, [FromBody] UpdatePaymentMilestoneCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeletePaymentMilestoneCommand { Id = id }, cancellationToken)).ToResult();
}
