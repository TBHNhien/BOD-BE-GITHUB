using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmOpportunities.Commands.CloseLostCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.CloseWonCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.CreateCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.DeleteCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunity;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityDates;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityFinancials;
using Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunityStage;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunities;
using Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityDetails;
using Application.Handlers.CrmOpportunities.Queries.GetCrmOpportunityPipeline;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CrmOpportunityEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/crm/opportunities")
            .RequireAuthorization()
            .WithTags("CRM Opportunities")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/pipeline", GetPipelineAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.ReadAll)
            .WithName("CrmOpportunity.GetPipeline")
            .WithSummary("Get CRM opportunity pipeline")
            .WithDescription("Return open CRM opportunities grouped by pipeline stage with count, total value, and weighted value per stage.")
            .Produces<AppResponse<CrmOpportunityPipelineResponse>>(StatusCodes.Status200OK);

        group.MapGet("", GetListAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.ReadAll)
            .WithName("CrmOpportunity.GetList")
            .WithSummary("Search and list CRM opportunities")
            .WithDescription("Return paged CRM opportunities with search and filters for stage, opportunity type, owner, partner, and lead.")
            .Produces<AppResponse<IPaginate<CrmOpportunityListItemResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Read)
            .WithName("CrmOpportunity.GetDetails")
            .WithSummary("Get CRM opportunity details and stage history")
            .WithDescription("Return opportunity details, workflow progress step, linked lead/partner/project, and stage transition history.")
            .Produces<AppResponse<CrmOpportunityDetailResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Create)
            .WithName("CrmOpportunity.Create")
            .WithSummary("Create a new CRM opportunity")
            .Accepts<CreateCrmOpportunityCommand>("application/json")
            .Produces<AppResponse<CrmOpportunityCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Update)
            .WithName("CrmOpportunity.Update")
            .WithSummary("Update an open CRM opportunity")
            .Accepts<UpdateCrmOpportunityCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}/stage", UpdateStageAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Update)
            .WithName("CrmOpportunity.UpdateStage")
            .WithSummary("Update CRM opportunity stage (supports open stages, CLOSED_WON, and CLOSED_LOST)")
            .WithDescription("Move an open opportunity between stages. Setting stage to CLOSED_WON automatically activates or creates the customer on partners; setting CLOSED_LOST requires lostReason.")
            .Accepts<UpdateCrmOpportunityStageCommand>("application/json")
            .Produces<AppResponse<UpdateCrmOpportunityStageResultDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/close-won", CloseWonAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Close)
            .WithName("CrmOpportunity.CloseWon")
            .WithSummary("Close an open opportunity as won and fulfill by need type (Project, Digital Transformation, or SaaS)")
            .WithDescription("For SaaS/MebiOS opportunities, accepts optional cost and costNote, creates/updates a SaasContract, and is idempotent if re-submitted on an already CLOSED_WON SaaS opportunity.")
            .Accepts<CloseWonCrmOpportunityCommand>("application/json")
            .Produces<AppResponse<CloseWonCrmOpportunityResultDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}/dates", UpdateDatesAsync)
            .RequireAuthorization($"{Permissions.CrmOpportunity.Update}|{Permissions.CrmOpportunity.Close}")
            .WithName("CrmOpportunity.UpdateDates")
            .WithSummary("Update opportunity dates (createdAt, expectedCloseDate, closedAt)")
            .WithDescription("Partially updates opportunity dates for any stage (open, CLOSED_WON, or CLOSED_LOST). Updates stage history timestamps and syncs SaasContract.SignedAt when closedAt changes on a won SaaS opportunity.")
            .Accepts<UpdateCrmOpportunityDatesCommand>("application/json")
            .Produces<AppResponse<CrmOpportunityDetailResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id}/financials", UpdateWonFinancialsAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Close)
            .WithName("CrmOpportunity.UpdateWonFinancials")
            .WithSummary("Update confirmed financials (finalValue, cost, costNote, closedAt) on a CLOSED_WON MebiOS/SaaS opportunity")
            .WithDescription("Updates opportunity financials and synchronizes the linked SaasContract atomically. Rejects lowering finalValue below scheduled or collected amounts.")
            .Accepts<UpdateCrmOpportunityFinancialsCommand>("application/json")
            .Produces<AppResponse<CrmOpportunityDetailResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/close-lost", CloseLostAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Close)
            .WithName("CrmOpportunity.CloseLost")
            .WithSummary("Close an open opportunity as lost with a reason")
            .Accepts<CloseLostCrmOpportunityCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Delete)
            .WithName("CrmOpportunity.Delete")
            .WithSummary("Soft-delete a CRM opportunity")
            .WithDescription("Soft-delete an open or lost CRM opportunity. If linked to a CONVERTED lead with no other remaining opportunities, reverts the lead status back to QUALIFIED.")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoint;
    }

    private static async Task<IResult> GetPipelineAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] CrmOpportunityType? opportunityType = null,
        [FromQuery] ulong? ownerUserId = null)
    {
        var response = await mediator.Send(new GetCrmOpportunityPipelineQuery
        {
            Q = q,
            OpportunityType = opportunityType,
            OwnerUserId = ownerUserId
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetListAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] CrmPipelineStage? stage = null,
        [FromQuery] CrmOpportunityType? opportunityType = null,
        [FromQuery] string? needDescription = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? partnerId = null,
        [FromQuery] ulong? leadId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetCrmOpportunitiesQuery
        {
            Q = q,
            Stage = stage,
            OpportunityType = opportunityType,
            NeedDescription = needDescription,
            OwnerUserId = ownerUserId,
            PartnerId = partnerId,
            LeadId = leadId,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetCrmOpportunityDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateCrmOpportunityCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmOpportunityCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateStageAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmOpportunityStageCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CloseWonAsync(
        [FromRoute] ulong id,
        [FromBody] CloseWonCrmOpportunityCommand? request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var command = request ?? new CloseWonCrmOpportunityCommand();
        command.Id = id;
        var response = await mediator.Send(command, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateDatesAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmOpportunityDatesCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateWonFinancialsAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmOpportunityFinancialsCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CloseLostAsync(
        [FromRoute] ulong id,
        [FromBody] CloseLostCrmOpportunityCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteCrmOpportunityCommand { Id = id }, cancellationToken);
        return response.ToResult(context);
    }
}
