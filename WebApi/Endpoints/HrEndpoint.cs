using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Handlers.Hr.Queries.GetHrDepartments;
using Application.Handlers.Hr.Queries.GetHrEmployees;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class HrEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/hr")
            .RequireAuthorization()
            .WithTags("HR")
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/departments", GetDepartmentsAsync)
            .RequireAuthorization(Permissions.Hr.Read)
            .WithName("Hr.GetDepartments")
            .WithSummary("Get synced HR departments")
            .WithDescription("Return departments synced from HR System along with active employee headcount per department.")
            .Produces<AppResponse<List<HrDepartmentResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/employees", GetEmployeesAsync)
            .RequireAuthorization(Permissions.Hr.Read)
            .WithName("Hr.GetEmployees")
            .WithSummary("Search and list synced HR employees")
            .WithDescription("Return paged employees synced from HR System with optional filters for department, status, and join date range.")
            .Produces<AppResponse<IPaginate<HrEmployeeResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        return endpoint;
    }

    private static async Task<IResult> GetDepartmentsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] bool includeInactive = false)
    {
        var response = await mediator.Send(new GetHrDepartmentsQuery
        {
            IncludeInactive = includeInactive
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> GetEmployeesAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] ulong? departmentId = null,
        [FromQuery] HrEmployeeStatus? status = null,
        [FromQuery] bool includeResigned = true,
        [FromQuery] DateOnly? joinDateFrom = null,
        [FromQuery] DateOnly? joinDateTo = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetHrEmployeesQuery
        {
            Q = q,
            DepartmentId = departmentId,
            Status = status,
            IncludeResigned = includeResigned,
            JoinDateFrom = joinDateFrom,
            JoinDateTo = joinDateTo,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);

        return response.ToResult(context);
    }
}
