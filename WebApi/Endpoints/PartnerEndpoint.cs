using System.Data.Common;
using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.Commands.CreatePartner;
using Application.Handlers.Partners.Commands.CreatePartnerContact;
using Application.Handlers.Partners.Commands.DeletePartner;
using Application.Handlers.Partners.Commands.DeletePartnerContact;
using Application.Handlers.Partners.Commands.UpdatePartner;
using Application.Handlers.Partners.Commands.UpdatePartnerContact;
using Application.Handlers.Partners.DTOs;
using Application.Handlers.Partners.Queries.GetAllPartners;
using Application.Handlers.Partners.Queries.GetPartnerContacts;
using Application.Handlers.Partners.Queries.GetPartnerDetails;
using Application.Handlers.Partners.Queries.GetPartnerProducts;
using Application.Handlers.Partners.Queries.GetPartners;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class PartnerEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/partners")
            .RequireAuthorization()
            .WithTags("Partners")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetPartnersAsync)
            .RequireAuthorization(Permissions.Partner.ReadAll)
            .WithName("Partner.GetPartners")
            .WithSummary("Search and list partners")
            .WithDescription("Search Partner, directly linked Product and Project code/name. Filter by productId and projectId with AND semantics. Return unique relationship summaries and counts.")
            .Produces<AppResponse<IPaginate<PartnerListItemResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/all", GetAllPartnersAsync)
            .RequireAuthorization(Permissions.Partner.ReadAll)
            .WithName("Partner.GetAllPartners")
            .WithSummary("Get all partners without pagination")
            .WithDescription("Return all non-deleted partners using the same filters, sorting, and relationship summaries as GET /api/partners without pagination.")
            .Produces<AppResponse<List<PartnerListItemResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetPartnerDetailsAsync)
            .RequireAuthorization(Permissions.Partner.Read)
            .WithName("Partner.GetDetails")
            .WithSummary("Get partner details")
            .WithDescription("Include direct Product and Project relationships with each role; relationship notes are omitted.")
            .Produces<AppResponse<PartnerDetailResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/products", GetPartnerProductsAsync)
            .RequireAuthorization(Permissions.Partner.Read)
            .WithName("Partner.GetProducts")
            .WithSummary("Get links to partner products")
            .Produces<AppResponse<List<PartnerProductResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreatePartnerAsync)
            .RequireAuthorization(Permissions.Partner.Create)
            .WithName("Partner.Create")
            .WithSummary("Create a partner")
            .WithDescription("The server generates the code from the name (up to 10 characters).")
            .Accepts<CreatePartnerCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdatePartnerAsync)
            .RequireAuthorization(Permissions.Partner.Update)
            .WithName("Partner.Update")
            .WithSummary("Replace editable partner fields")
            .Accepts<UpdatePartnerCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeletePartnerAsync)
            .RequireAuthorization(Permissions.Partner.Delete)
            .WithName("Partner.Delete")
            .WithSummary("Soft-delete a partner")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/contacts", GetPartnerContactsAsync)
            .RequireAuthorization(Permissions.Partner.Read)
            .WithName("Partner.GetContacts")
            .WithSummary("Get contact list of a partner")
            .Produces<AppResponse<List<PartnerContactResponse>>>()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/contacts", CreatePartnerContactAsync)
            .RequireAuthorization(Permissions.Partner.Update)
            .WithName("Partner.CreateContact")
            .WithSummary("Add a contact person to a partner")
            .Accepts<CreatePartnerContactCommand>("application/json")
            .Produces<AppResponse<PartnerContactResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/contacts/{contactId}", UpdatePartnerContactAsync)
            .RequireAuthorization(Permissions.Partner.Update)
            .WithName("Partner.UpdateContact")
            .WithSummary("Update a contact person of a partner")
            .Accepts<UpdatePartnerContactCommand>("application/json")
            .Produces<AppResponse<PartnerContactResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}/contacts/{contactId}", DeletePartnerContactAsync)
            .RequireAuthorization(Permissions.Partner.Update)
            .WithName("Partner.DeleteContact")
            .WithSummary("Soft-delete a contact person from a partner (hides everywhere)")
            .Produces(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetPartnersAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] string? partnerType = null,
        [FromQuery] string? status = null,
        [FromQuery] bool? excludeDraft = null,
        [FromQuery] bool? isCustomer = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] ulong? productId = null,
        [FromQuery] ulong? projectId = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetPartnersQuery
        {
            Q = q,
            PartnerType = partnerType,
            Status = status,
            ExcludeDraft = excludeDraft,
            IsCustomer = isCustomer,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            ProductId = productId,
            ProjectId = projectId,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetAllPartnersAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] string? partnerType = null,
        [FromQuery] string? status = null,
        [FromQuery] bool? excludeDraft = null,
        [FromQuery] bool? isCustomer = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] ulong? productId = null,
        [FromQuery] ulong? projectId = null,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetAllPartnersQuery
        {
            Q = q,
            PartnerType = partnerType,
            Status = status,
            ExcludeDraft = excludeDraft,
            IsCustomer = isCustomer,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            ProductId = productId,
            ProjectId = projectId,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetPartnerDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetPartnerDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetPartnerProductsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetPartnerProductsQuery { Id = id }, cancellationToken)).ToResult();

    private static async Task<IResult> CreatePartnerAsync(
        [FromBody] CreatePartnerCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdatePartnerAsync(
        [FromRoute] ulong id, [FromBody] UpdatePartnerCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> DeletePartnerAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeletePartnerCommand { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetPartnerContactsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetPartnerContactsQuery { PartnerId = id }, cancellationToken)).ToResult();

    private static async Task<IResult> CreatePartnerContactAsync(
        [FromRoute] ulong id, [FromBody] CreatePartnerContactCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.PartnerId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdatePartnerContactAsync(
        [FromRoute] ulong id, [FromRoute] ulong contactId, [FromBody] UpdatePartnerContactCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.PartnerId = id;
        request.ContactId = contactId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeletePartnerContactAsync(
        [FromRoute] ulong id, [FromRoute] ulong contactId,
        IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new DeletePartnerContactCommand { PartnerId = id, ContactId = contactId }, cancellationToken)).ToResult();

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_partners_code" })
        {
            return AppResponse.Fail(MessageConstants.Partner.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException
                                            or InvalidOperationException { InnerException: DbException })
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<PartnerEndpoint>>()
                .LogError(exception, "Partner data access failed.");
            return Results.Problem(title: MessageConstants.Http.InternalServerError,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
