using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Queries.GetProjectContract;
using Application.Handlers.Projects.Commands.UpsertProjectContract;
using Application.Handlers.Projects.Queries.GetProjectPhases;
using Application.Handlers.Projects.Commands.CreateProjectPhase;
using Application.Handlers.Projects.Queries.GetProjectPhase;
using Application.Handlers.Projects.Commands.UpdateProjectPhase;
using Application.Handlers.Projects.Commands.DeleteProjectPhase;
using Application.Handlers.Projects.Queries.GetProjectPhaseFinances;
using Application.Handlers.Projects.Queries.GetLatestProjectPhaseFinance;
using Application.Handlers.Projects.Commands.CreateProjectPhaseFinance;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public partial class ProjectEndpoint
{
    private static void MapProjectBaseRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/{id}/contract", GetProjectContractAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectContract")
            .WithSummary("Get the main project contract")
            .Produces<AppResponse<ProjectContractResponse?>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/contract", UpsertProjectContractAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpsertProjectContract")
            .WithSummary("Create or replace the main project contract")
            .Accepts<UpsertProjectContractCommand>("application/json")
            .Produces<AppResponse<ProjectContractResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/phases", GetProjectPhasesAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectPhases")
            .WithSummary("List project phases in sequence order")
            .Produces<AppResponse<List<ProjectPhaseResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/phases", CreateProjectPhaseAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.CreateProjectPhase")
            .WithSummary("Create a project phase")
            .Accepts<CreateProjectPhaseCommand>("application/json")
            .Produces<AppResponse<ProjectPhaseResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/phases/{phaseId}", GetProjectPhaseAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectPhase")
            .WithSummary("Get a project phase")
            .Produces<AppResponse<ProjectPhaseResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id}/phases/{phaseId}", UpdateProjectPhaseAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpdateProjectPhase")
            .WithSummary("Update a project phase")
            .WithDescription("Omitted fields are kept. Send null to clear optional fields.")
            .Accepts<UpdateProjectPhaseCommand>("application/json")
            .Produces<AppResponse<ProjectPhaseResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}/phases/{phaseId}", DeleteProjectPhaseAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.DeleteProjectPhase")
            .WithSummary("Delete a phase before it starts")
            .Produces<AppResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/phases/{phaseId}/finances", GetProjectPhaseFinancesAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectPhaseFinances")
            .WithSummary("Get phase finance history")
            .Produces<AppResponse<IPaginate<ProjectPhaseFinanceResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/phases/{phaseId}/finances/latest", GetLatestProjectPhaseFinanceAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetLatestProjectPhaseFinance")
            .WithSummary("Get the latest phase finance snapshot")
            .Produces<AppResponse<ProjectPhaseFinanceResponse?>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/phases/{phaseId}/finances", CreateProjectPhaseFinanceAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.CreateProjectPhaseFinance")
            .WithSummary("Append a phase finance snapshot")
            .WithDescription("Omitted and null finance amounts are both unknown for this snapshot. Omit recordedAt to use the server time.")
            .Accepts<CreateProjectPhaseFinanceCommand>("application/json")
            .Produces<AppResponse<ProjectPhaseFinanceResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);
    }

    private static async Task<IResult> GetProjectContractAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectContractQuery
        {
            ProjectId = id
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpsertProjectContractAsync(
        [FromRoute] ulong id, [FromBody] UpsertProjectContractCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.ProjectId = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectPhasesAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectPhasesQuery
        {
            ProjectId = id
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProjectPhaseAsync(
        [FromRoute] ulong id, [FromBody] CreateProjectPhaseCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.ProjectId = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectPhaseAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectPhaseQuery
        {
            ProjectId = id,
            PhaseId = phaseId
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProjectPhaseAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, [FromBody] UpdateProjectPhaseCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.ProjectId = id;
        request.PhaseId = phaseId;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> DeleteProjectPhaseAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteProjectPhaseCommand
        {
            ProjectId = id,
            PhaseId = phaseId
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectPhaseFinancesAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] int page = 1, [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetProjectPhaseFinancesQuery
        {
            ProjectId = id,
            PhaseId = phaseId,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetLatestProjectPhaseFinanceAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetLatestProjectPhaseFinanceQuery
        {
            ProjectId = id,
            PhaseId = phaseId
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProjectPhaseFinanceAsync(
        [FromRoute] ulong id, [FromRoute] ulong phaseId, [FromBody] CreateProjectPhaseFinanceCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.ProjectId = id;
        request.PhaseId = phaseId;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }
}
