using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasContracts.DTOs;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class SaasContractEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var contracts = endpoint.MapGroup("/api/saas-contracts")
            .WithTags("SaaS Contracts & Payments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        contracts.MapGet("", GetContractsAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasContract.GetList")
            .WithSummary("List SaaS financial contracts with scheduled and collected totals")
            .Produces<AppResponse<List<SaasContractResponse>>>();

        contracts.MapGet("/{id}", GetContractDetailsAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasContract.GetDetails")
            .WithSummary("Get SaaS financial contract details with payment schedules and receipts")
            .Produces<AppResponse<SaasContractResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        contracts.MapPost("", CreateContractAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Create)
            .WithName("SaasContract.Create")
            .WithSummary("Create a manual SaaS financial contract linked to an existing subscription")
            .Produces<AppResponse<SaasContractResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        contracts.MapPut("/{id}", UpdateContractAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Update)
            .WithName("SaasContract.Update")
            .WithSummary("Update SaaS contract value, dates, billing cycle, and notes")
            .Produces<AppResponse<SaasContractResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapPatch("/{id}/cancel", CancelContractAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Delete)
            .WithName("SaasContract.Cancel")
            .WithSummary("Cancel a SaaS financial contract (blocked if valid receipts exist)")
            .Produces<AppResponse<SaasContractResponse>>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        contracts.MapGet("/{contractId}/payment-schedules", GetSchedulesAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasPaymentSchedule.GetByContract")
            .WithSummary("List payment schedules and receipts for a SaaS contract")
            .Produces<AppResponse<List<SaasPaymentScheduleResponse>>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        contracts.MapPost("/{contractId}/payment-schedules", CreateScheduleAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Create)
            .WithName("SaasPaymentSchedule.Create")
            .WithSummary("Manually add a receivable payment schedule to a SaaS contract")
            .Produces<AppResponse<SaasPaymentScheduleResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var schedules = endpoint.MapGroup("/api/saas-payment-schedules")
            .WithTags("SaaS Contracts & Payments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        schedules.MapPut("/{id}", UpdateScheduleAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Update)
            .WithName("SaasPaymentSchedule.Update")
            .WithSummary("Update a SaaS payment schedule")
            .Produces<AppResponse<SaasPaymentScheduleResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        schedules.MapDelete("/{id}", DeleteScheduleAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Delete)
            .WithName("SaasPaymentSchedule.Delete")
            .WithSummary("Soft-delete a SaaS payment schedule (blocked if valid receipts exist)")
            .Produces<AppResponse>()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        schedules.MapGet("/{scheduleId}/receipts", GetReceiptsAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasReceipt.GetBySchedule")
            .WithSummary("List cash receipts for a SaaS payment schedule")
            .Produces<AppResponse<List<SaasReceiptResponse>>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        schedules.MapPost("/{scheduleId}/receipts", CreateReceiptAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Create)
            .WithName("SaasReceipt.Create")
            .WithSummary("Record a manual cash receipt for a SaaS payment schedule")
            .Produces<AppResponse<SaasReceiptResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        var receipts = endpoint.MapGroup("/api/saas-receipts")
            .WithTags("SaaS Contracts & Payments")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        receipts.MapPut("/{id}", UpdateReceiptAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Update)
            .WithName("SaasReceipt.Update")
            .WithSummary("Update an active (non-voided) SaaS receipt")
            .Produces<AppResponse<SaasReceiptResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        receipts.MapPost("/{id}/void", VoidReceiptAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Delete)
            .WithName("SaasReceipt.Void")
            .WithSummary("Void a SaaS receipt while preserving financial audit history")
            .Produces<AppResponse<SaasReceiptResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetContractsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] ulong? productId = null,
        [FromQuery] ulong? partnerId = null,
        [FromQuery] ulong? subscriptionId = null,
        [FromQuery] SaasContractStatus? status = null,
        [FromQuery] DateOnly? from = null,
        [FromQuery] DateOnly? to = null) =>
        (await mediator.Send(new GetSaasContractsQuery(productId, partnerId, subscriptionId, status, from, to), cancellationToken)).ToResult();

    private static async Task<IResult> GetContractDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetSaasContractDetailsQuery(id), cancellationToken)).ToResult();

    private static async Task<IResult> CreateContractAsync(
        [FromBody] CreateSaasContractCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateContractAsync(
        [FromRoute] ulong id, [FromBody] UpdateSaasContractCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> CancelContractAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new CancelSaasContractCommand(id), cancellationToken)).ToResult();

    private static async Task<IResult> GetSchedulesAsync(
        [FromRoute] ulong contractId, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetSaasPaymentSchedulesQuery(contractId), cancellationToken)).ToResult();

    private static async Task<IResult> CreateScheduleAsync(
        [FromRoute] ulong contractId, [FromBody] CreateSaasPaymentScheduleCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.ContractId = contractId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdateScheduleAsync(
        [FromRoute] ulong id, [FromBody] UpdateSaasPaymentScheduleCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteScheduleAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteSaasPaymentScheduleCommand(id), cancellationToken)).ToResult();

    private static async Task<IResult> GetReceiptsAsync(
        [FromRoute] ulong scheduleId, IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] bool includeVoided = false) =>
        (await mediator.Send(new GetSaasReceiptsQuery(scheduleId, includeVoided), cancellationToken)).ToResult();

    private static async Task<IResult> CreateReceiptAsync(
        [FromRoute] ulong scheduleId, [FromBody] CreateSaasReceiptCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.PaymentScheduleId = scheduleId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdateReceiptAsync(
        [FromRoute] ulong id, [FromBody] UpdateSaasReceiptCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> VoidReceiptAsync(
        [FromRoute] ulong id, [FromBody] VoidSaasReceiptCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }
}
