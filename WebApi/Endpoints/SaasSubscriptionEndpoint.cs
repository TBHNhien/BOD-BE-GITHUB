using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.SaasSubscriptions.Commands.CreateSaasSubscription;
using Application.Handlers.SaasSubscriptions.Commands.DeleteSaasSubscription;
using Application.Handlers.SaasSubscriptions.Commands.UpdateSaasSubscription;
using Application.Handlers.SaasSubscriptions.DTOs;
using Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptions;
using Application.Handlers.SaasSubscriptions.Queries.GetSaasSubscriptionsPaged;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class SaasSubscriptionEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/saas-subscriptions")
            .WithTags("SaaS Subscriptions")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetSaasSubscriptionsAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasSubscription.GetSaasSubscriptions")
            .WithSummary("List SaaS subscriptions")
            .WithDescription("Filter by status, partnerId, productId or saasCategoryId. Newest start date first. MRR is monthly recurring revenue in VND.")
            .Produces<AppResponse<List<SaasSubscriptionResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/paged", GetSaasSubscriptionsPagedAsync)
            .RequireAuthorization(Permissions.SaasSubscription.ReadAll)
            .WithName("SaasSubscription.GetSaasSubscriptionsPaged")
            .WithSummary("List paged SaaS subscriptions")
            .WithDescription("Paged list of SaaS subscriptions with all filters from get-list (status, partnerId, productId, saasCategoryId) plus optional search, page and pageSize. Newest start date first.")
            .Produces<AppResponse<IPaginate<SaasSubscriptionResponse>>>()
            .ProducesValidationProblem();

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Create)
            .WithName("SaasSubscription.Create")
            .WithSummary("Create a SaaS subscription order")
            .WithDescription("Requires partnerId (customer) and productId. saasCategoryId is optional and must belong to the selected product. Auto-fills customerName, productName, billingCycle/listPrice snapshot, default MRR, and renewedAt=endDate when status is RENEWED.")
            .Produces<AppResponse<SaasSubscriptionResponse>>()
            .ProducesValidationProblem();

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Update)
            .WithName("SaasSubscription.Update")
            .WithSummary("Replace a SaaS subscription")
            .Produces<AppResponse<SaasSubscriptionResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.SaasSubscription.Delete)
            .WithName("SaasSubscription.Delete")
            .WithSummary("Soft-delete a SaaS subscription")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetSaasSubscriptionsAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] SaasSubscriptionStatus? status = null,
        [FromQuery] ulong? partnerId = null,
        [FromQuery] ulong? productId = null,
        [FromQuery] ulong? saasCategoryId = null) =>
        (await mediator.Send(new GetSaasSubscriptionsQuery(status, partnerId, productId, saasCategoryId), cancellationToken)).ToResult();

    private static async Task<IResult> GetSaasSubscriptionsPagedAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] SaasSubscriptionStatus? status = null,
        [FromQuery] ulong? partnerId = null,
        [FromQuery] ulong? productId = null,
        [FromQuery] ulong? saasCategoryId = null,
        [FromQuery] string? search = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize) =>
        (await mediator.Send(
            new GetSaasSubscriptionsPagedQuery(status, partnerId, productId, saasCategoryId, search, page, pageSize),
            cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateSaasSubscriptionCommand request, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id, [FromBody] UpdateSaasSubscriptionCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteSaasSubscriptionCommand { Id = id }, cancellationToken)).ToResult();
}
