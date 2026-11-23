using System.Data.Common;
using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Industries.Commands.CreateIndustry;
using Application.Handlers.Industries.Commands.DeleteIndustry;
using Application.Handlers.Industries.Commands.UpdateIndustry;
using Application.Handlers.Industries.DTOs;
using Application.Handlers.Industries.Queries.GetIndustryDetails;
using Application.Handlers.Industries.Queries.GetIndustryList;
using Application.Handlers.Industries.Queries.GetIndustries;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class IndustryEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/industries")
            .RequireAuthorization()
            .WithTags("Industries")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status500InternalServerError)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetIndustriesAsync)
            .RequireAuthorization(Permissions.Industry.ReadAll)
            .WithName("Industry.GetIndustries")
            .WithSummary("Get shared industry options")
            .WithDescription("Return all non-deleted industries, including inactive ones, ordered by name then ID. No pagination or search.")
            .Produces<AppResponse<List<IndustryLookupResponse>>>();

        group.MapGet("/management", GetIndustryListAsync)
            .RequireAuthorization(Permissions.Industry.ReadAll)
            .WithName("Industry.GetIndustryList")
            .WithSummary("Search and list industries")
            .Produces<AppResponse<IPaginate<IndustryResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetIndustryDetailsAsync)
            .RequireAuthorization(Permissions.Industry.Read)
            .WithName("Industry.GetDetails")
            .WithSummary("Get industry details")
            .Produces<AppResponse<IndustryResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateIndustryAsync)
            .RequireAuthorization(Permissions.Industry.Create)
            .WithName("Industry.Create")
            .WithSummary("Create an industry")
            .WithDescription("The server generates the code from the name (up to 10 characters).")
            .Accepts<CreateIndustryCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateIndustryAsync)
            .RequireAuthorization(Permissions.Industry.Update)
            .WithName("Industry.Update")
            .WithSummary("Replace editable industry fields")
            .Accepts<UpdateIndustryCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteIndustryAsync)
            .RequireAuthorization(Permissions.Industry.Delete)
            .WithName("Industry.Delete")
            .WithSummary("Soft-delete an industry")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetIndustriesAsync(
        IMediator mediator, CancellationToken cancellationToken) =>
        (await mediator.Send(new GetIndustriesQuery(), cancellationToken)).ToResult();

    private static async Task<IResult> GetIndustryListAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetIndustryListQuery
        {
            Q = q,
            IsActive = isActive,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetIndustryDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetIndustryDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateIndustryAsync(
        [FromBody] CreateIndustryCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateIndustryAsync(
        [FromRoute] ulong id, [FromBody] UpdateIndustryCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> DeleteIndustryAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteIndustryCommand { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_industries_code" })
        {
            return AppResponse.Fail(MessageConstants.Industry.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (Exception exception) when (exception is DbUpdateException or DbException
                                            or InvalidOperationException { InnerException: DbException })
        {
            context.HttpContext.RequestServices.GetRequiredService<ILogger<IndustryEndpoint>>()
                .LogError(exception, "Industry data access failed.");
            return Results.Problem(title: MessageConstants.Http.InternalServerError,
                statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}
