using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.CrmAnalytics.DTOs;
using Application.Handlers.CrmCustomers.Commands.CreateCrmCrossSell;
using Application.Handlers.CrmCustomers.Commands.CreateCrmCustomer;
using Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomer;
using Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomerCode;
using Application.Handlers.CrmCustomers.Queries.GetCrmCustomer360;
using Application.Handlers.CrmCustomers.Queries.GetCrmCustomerPortfolio;
using Application.Handlers.CrmOpportunities.DTOs;
using Application.Handlers.Partners.Commands.CreatePartnerContact;
using Application.Handlers.Partners.Commands.DeletePartnerContact;
using Application.Handlers.Partners.Commands.UpdatePartnerContact;
using Application.Handlers.Partners.DTOs;
using Application.Handlers.Partners.Queries.GetPartnerContacts;
using Application.Interfaces.Services;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class CrmCustomerEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/crm/customers")
            .RequireAuthorization()
            .WithTags("CRM Customers")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/portfolio", GetPortfolioAsync)
            .RequireAuthorization(Permissions.CrmCustomer.ReadAll)
            .WithName("CrmCustomer.GetPortfolio")
            .WithSummary("Get CRM customer portfolio")
            .WithDescription("Return paged customers along with total customers, new customers in period, annual revenue, and open cross-sell KPIs.")
            .Produces<AppResponse<CrmCustomerPortfolioResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapGet("/{id}/360", GetCustomer360Async)
            .RequireAuthorization(Permissions.CrmCustomer.Read)
            .WithName("CrmCustomer.Get360")
            .WithSummary("Get customer 360 profile")
            .WithDescription("Return unified customer profile including linked projects, SaaS products, revenue summary, opportunities, and leads.")
            .Produces<AppResponse<CrmCustomer360Response>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateCustomerAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Create)
            .AddEndpointFilter(HandleCodeConflictAsync)
            .WithName("CrmCustomer.Create")
            .WithSummary("Create CRM customer")
            .WithDescription("Manually create a CRM customer directly without going through Lead or Opportunity. Code is auto-generated from the customer name (unique across all partners, including soft-deleted records).")
            .Accepts<CreateCrmCustomerCommand>("application/json")
            .Produces<AppResponse<CrmCustomerCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateCustomerAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .AddEndpointFilter(HandleCodeConflictAsync)
            .WithName("CrmCustomer.Update")
            .WithSummary("Update CRM customer")
            .WithDescription("Optionally update code (trimmed, up to 100 characters). Omitted or null code keeps the current code. Codes must be unique across all partners, including soft-deleted records.")
            .Accepts<UpdateCrmCustomerCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}/code", UpdateCustomerCodeAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .AddEndpointFilter(HandleCodeConflictAsync)
            .WithName("CrmCustomer.UpdateCode")
            .WithSummary("Update only the CRM customer code")
            .WithDescription("Update only code without replacing other customer fields. Code is required, trimmed, up to 100 characters, and unique across all partners, including soft-deleted records.")
            .Accepts<UpdateCrmCustomerCodeCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/cross-sell", CreateCrossSellAsync)
            .RequireAuthorization(Permissions.CrmOpportunity.Create)
            .WithName("CrmCustomer.CreateCrossSell")
            .WithSummary("Create a cross-sell/upsell opportunity directly from Customer 360")
            .Accepts<CreateCrmCrossSellCommand>("application/json")
            .Produces<AppResponse<CrmOpportunityCreatedResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/contacts", GetContactsAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Read)
            .WithName("CrmCustomer.GetContacts")
            .WithSummary("Get contact list of a CRM customer")
            .Produces<AppResponse<List<PartnerContactResponse>>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/contacts", CreateContactAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .WithName("CrmCustomer.CreateContact")
            .WithSummary("Add a contact person to a CRM customer")
            .Accepts<CreatePartnerContactCommand>("application/json")
            .Produces<AppResponse<PartnerContactResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/contacts/{contactId}", UpdateContactAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .WithName("CrmCustomer.UpdateContact")
            .WithSummary("Update a contact person of a CRM customer")
            .Accepts<UpdatePartnerContactCommand>("application/json")
            .Produces<AppResponse<PartnerContactResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}/contacts/{contactId}", DeleteContactAsync)
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .WithName("CrmCustomer.DeleteContact")
            .WithSummary("Soft-delete a contact person from a CRM customer (hides everywhere)")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/logo", async (ulong id, IFormFile file, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.UploadCustomerLogoAsync(id, file, ct)).ToResult())
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .DisableAntiforgery()
            .WithName("CrmCustomer.UploadLogo")
            .WithSummary("Upload or replace a customer logo image (PNG/JPG/WEBP/GIF, max 5MB)")
            .Produces<AppResponse<EntityLogoUploadResult>>(StatusCodes.Status200OK);

        group.MapDelete("/{id}/logo", async (ulong id, IEntityLogoService logoService, CancellationToken ct) =>
            (await logoService.DeleteCustomerLogoAsync(id, ct)).ToResult())
            .RequireAuthorization(Permissions.CrmCustomer.Update)
            .WithName("CrmCustomer.DeleteLogo")
            .WithSummary("Remove the logo of a customer");

        group.MapGet("/{id}/logo", async (ulong id, IEntityLogoService logoService, HttpContext httpContext, CancellationToken ct) =>
        {
            var file = await logoService.GetCustomerLogoStreamAsync(id, ct);
            if (file == null) return Results.NotFound();
            httpContext.Response.Headers.CacheControl = "private, max-age=3600";
            return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
        }).RequireAuthorization()
            .WithName("CrmCustomer.GetLogo")
            .WithSummary("Stream the logo image of a customer");

        return endpoint;
    }

    private static async Task<IResult> GetPortfolioAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] int? year = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] ulong? ownerUserId = null,
        [FromQuery] string? status = null,
        [FromQuery] bool? excludeDraft = null,
        [FromQuery] bool? isCustomer = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetCrmCustomerPortfolioQuery
        {
            Q = q,
            Year = year,
            IndustryId = industryId,
            OwnerUserId = ownerUserId,
            Status = status,
            ExcludeDraft = excludeDraft,
            IsCustomer = isCustomer,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetCustomer360Async(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetCrmCustomer360Query { Id = id }, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateCustomerAsync(
        [FromBody] CreateCrmCustomerCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateCustomerAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmCustomerCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateCustomerCodeAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateCrmCustomerCodeCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async ValueTask<object?> HandleCodeConflictAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_partners_code" })
        {
            return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict)
                .ToResult(context.HttpContext);
        }
    }

    private static async Task<IResult> CreateCrossSellAsync(
        [FromRoute] ulong id,
        [FromBody] CreateCrmCrossSellCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.CustomerId = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetContactsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(
            new GetPartnerContactsQuery { PartnerId = id, CustomerOnly = true },
            cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateContactAsync(
        [FromRoute] ulong id,
        [FromBody] CreatePartnerContactCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.PartnerId = id;
        request.CustomerOnly = true;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateContactAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong contactId,
        [FromBody] UpdatePartnerContactCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.PartnerId = id;
        request.ContactId = contactId;
        request.CustomerOnly = true;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteContactAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong contactId,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(
            new DeletePartnerContactCommand { PartnerId = id, ContactId = contactId, CustomerOnly = true },
            cancellationToken);
        return response.ToResult(context);
    }
}
