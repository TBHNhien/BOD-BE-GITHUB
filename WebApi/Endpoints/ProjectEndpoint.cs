using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Commands.CreateProject;
using Application.Handlers.Projects.Commands.DeleteProject;
using Application.Handlers.Projects.Commands.UpdateProject;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Queries.GetProjectDetails;
using Application.Handlers.Projects.Queries.GetProjectLookups;
using Application.Handlers.Projects.Queries.GetProjects;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class ProjectEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/projects")
            .RequireAuthorization()
            .WithTags("Projects")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetProjectsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjects")
            .WithSummary("Get projects")
            .Produces<AppResponse<IPaginate<ProjectListItemResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/lookups", GetProjectLookupsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetLookups")
            .WithSummary("Get project form options")
            .Produces<AppResponse<ProjectLookupsResponse>>();

        group.MapGet("/{id}", GetProjectDetailsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetDetails")
            .WithSummary("Get project details and configuration")
            .Produces<AppResponse<ProjectDetailResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateProjectAsync)
            .RequireAuthorization(Permissions.Project.Create)
            .WithName("Project.Create")
            .WithSummary("Create a project and its configuration")
            .Accepts<CreateProjectCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateProjectAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.Update")
            .WithSummary("Update a project")
            .WithDescription("Send configuration or industryIds to update them. An empty industryIds array clears the links.")
            .Accepts<UpdateProjectCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}", DeleteProjectAsync)
            .RequireAuthorization(Permissions.Project.Delete)
            .WithName("Project.Delete")
            .WithSummary("Soft-delete a project")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetProjectsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] string? status = null,
        [FromQuery] string? scheduleStatus = null,
        [FromQuery] ulong? managerUserId = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetProjectsQuery
        {
            Q = q,
            Status = status,
            ScheduleStatus = scheduleStatus,
            ManagerUserId = managerUserId,
            IndustryId = industryId,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectLookupsAsync(IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectLookupsQuery(), cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProjectAsync(
        [FromBody] CreateProjectCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProjectAsync(
        [FromRoute] ulong id, [FromBody] UpdateProjectCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> DeleteProjectAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteProjectCommand { Id = id }, cancellationToken);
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
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_projects_code" })
        {
            // A concurrent write can pass the handler's uniqueness check.
            return AppResponse.Fail(MessageConstants.Project.AlreadyExists, statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_projects_application_user_manager_user_id" })
        {
            return AppResponse.Fail(MessageConstants.User.NotFound).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.ForeignKeyViolation, ConstraintName: "fk_project_industries_industries_industry_id" })
        {
            return AppResponse.Fail(MessageConstants.Project.IndustryNotFound).ToResult();
        }
    }
}
