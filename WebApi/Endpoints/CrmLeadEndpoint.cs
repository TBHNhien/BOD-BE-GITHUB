using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmLeads.Commands.ConvertCrmLead;
using Application.Handlers.CrmLeads.Commands.ConvertCrmLeadToCustomer;
using Application.Handlers.CrmLeads.Commands.CreateCrmLead;
using Application.Handlers.CrmLeads.Commands.DeleteCrmLead;
using Application.Handlers.CrmLeads.Commands.UpdateCrmLead;
using Application.Handlers.CrmLeads.Commands.UpdateCrmLeadDates;
using Application.Handlers.CrmLeads.DTOs;
using Application.Handlers.CrmLeads.Queries.GetCrmLeadDetails;
using Application.Handlers.CrmLeads.Queries.GetCrmLeads;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CrmLeadEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/crm/leads")
            .RequireAuthorization()
            .WithTags("CRM Leads")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetLeadsAsync)
            .RequireAuthorization(Permissions.CrmLead.ReadAll)
            .WithName("CrmLead.GetList")
            .WithSummary("Search and list CRM leads")
            .WithDescription("Return paged CRM leads with search, filters, and sorting (updatedAt, createdAt, priority, code, name, companyName, expectedValue).")
            .Produces<AppResponse<IPaginate<CrmLeadListItemResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/priority-top", GetPriorityTopLeadsAsync)
            .RequireAuthorization(Permissions.CrmLead.ReadAll)
            .WithName("CrmLead.GetPriorityTop")
            .WithSummary("Top priority CRM leads")
            .WithDescription("Return up to `limit` open leads (NEW, CONTACTED, QUALIFIED) ordered by priority tier (HIGH, MEDIUM, LOW), then total expected value, then newest first. Lower tiers fill the list when higher tiers have fewer leads than `limit`.")
            .Produces<AppResponse<IPaginate<CrmLeadListItemResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", GetLeadDetailsAsync)
            .RequireAuthorization(Permissions.CrmLead.Read)
            .WithName("CrmLead.GetDetails")
            .WithSummary("Get CRM lead details")
            .WithDescription("Return full lead profile including source, customer need, owner, linked partner, and converted opportunities.")
            .Produces<AppResponse<CrmLeadDetailResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateLeadAsync)
            .RequireAuthorization(Permissions.CrmLead.Create)
            .WithName("CrmLead.Create")
            .WithSummary("Create a new CRM lead")
            .Accepts<CreateCrmLeadCommand>("application/json")
            .Produces<AppResponse<CrmLeadCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateLeadAsync)
            .RequireAuthorization(Permissions.CrmLead.Update)
            .WithName("CrmLead.Update")
            .WithSummary("Update an existing CRM lead")
            .Accepts<UpdateCrmLeadCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}/dates", UpdateLeadDatesAsync)
            .RequireAuthorization($"{Permissions.CrmLead.Update}|{Permissions.CrmLead.Convert}")
            .WithName("CrmLead.UpdateDates")
            .WithSummary("Update CRM lead dates (createdAt, convertedAt)")
            .WithDescription("Partially updates lead createdAt and/or convertedAt (including CONVERTED leads). Updating convertedAt also synchronizes the primary linked opportunity createdAt and initial stage history.")
            .Accepts<UpdateCrmLeadDatesCommand>("application/json")
            .Produces<AppResponse<CrmLeadDetailResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteLeadAsync)
            .RequireAuthorization(Permissions.CrmLead.Delete)
            .WithName("CrmLead.Delete")
            .WithSummary("Soft-delete a CRM lead")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/convert", ConvertLeadAsync)
            .RequireAuthorization(Permissions.CrmLead.Convert)
            .WithName("CrmLead.Convert")
            .WithSummary("Convert a CRM lead into an Opportunity")
            .Accepts<ConvertCrmLeadCommand>("application/json")
            .Produces<AppResponse<ConvertCrmLeadResultDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/convert-to-customer", ConvertLeadToCustomerAsync)
            .RequireAuthorization(Permissions.CrmLead.Convert)
            .WithName("CrmLead.ConvertToCustomer")
            .WithSummary("Convert lead directly to customer")
            .WithDescription("Converts a lead into a customer and creates a CLOSED_WON opportunity atomically.")
            .Accepts<ConvertCrmLeadToCustomerCommand>("application/json")
            .Produces<AppResponse<ConvertCrmLeadToCustomerResultDto>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoint;
    }

    private static async Task<IResult> GetLeadsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] CrmLeadPriority? priority = null,
        [FromQuery] CrmLeadStatus? status = null,
        [FromQuery] CrmLeadSource? source = null,
        [FromQuery] string? needDescription = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] ulong? partnerId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetCrmLeadsQuery
        {
            Q = q,
            Priority = priority,
            Status = status,
            Source = source,
            NeedDescription = needDescription,
            IndustryId = industryId,
            OwnerUserId = ownerUserId,
            PartnerId = partnerId,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetPriorityTopLeadsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] int limit = 5)
    {
        var response = await mediator.Send(new GetCrmLeadsQuery
        {
            OnlyOpen = true,
            Page = 1,
            PageSize = Math.Clamp(limit, 1, 20),
            SortBy = "prioritytop"
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetLeadDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetCrmLeadDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateLeadAsync(
        [FromBody] CreateCrmLeadCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateLeadAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmLeadCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateLeadDatesAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmLeadDatesCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteLeadAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteCrmLeadCommand { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> ConvertLeadAsync(
        [FromRoute] ulong id,
        [FromBody] ConvertCrmLeadCommand? request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var command = request ?? new ConvertCrmLeadCommand();
        command.LeadId = id;
        var response = await mediator.Send(command, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> ConvertLeadToCustomerAsync(
        [FromRoute] ulong id,
        [FromBody] ConvertCrmLeadToCustomerCommand? request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var command = request ?? new ConvertCrmLeadToCustomerCommand();
        command.LeadId = id;
        var response = await mediator.Send(command, cancellationToken);
        return response.ToResult(context);
    }
}
