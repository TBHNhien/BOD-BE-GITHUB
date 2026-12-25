using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.Commands.CreateProject;
using Application.Handlers.Projects.Commands.CreateProjectProgressReport;
using Application.Handlers.Projects.Commands.DeleteProject;
using Application.Handlers.Projects.Commands.UpdateProject;
using Application.Handlers.Projects.Commands.UpdateProjectPartners;
using Application.Handlers.Projects.Commands.UpdateProjectSaasSubscriptions;
using Application.Handlers.Projects.Commands.UpdateProjectStatus;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Queries.GetLatestProjectFinance;
using Application.Handlers.Projects.Queries.GetProjectDashboard;
using Application.Handlers.Projects.Queries.GetProjectDetails;
using Application.Handlers.Projects.Queries.GetProjectFinances;
using Application.Handlers.Projects.Queries.GetProjectLookups;
using Application.Handlers.Projects.Queries.GetProjectPartners;
using Application.Handlers.Projects.Queries.GetProjectProducts;
using Application.Handlers.Projects.Queries.GetProjectProgressReports;
using Application.Handlers.Projects.Queries.GetProjectSaasSubscriptions;
using Application.Handlers.Projects.Queries.GetProjectStatusCounts;
using Application.Handlers.Projects.Queries.GetProjects;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public partial class ProjectEndpoint : IEndpoint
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
            .RequireAuthorization(Permissions.Project.ReadAll)
            .WithName("Project.GetProjects")
            .WithSummary("Get projects")
            .Produces<AppResponse<IPaginate<ProjectListItemResponse>>>()
            .ProducesValidationProblem();

        group.MapGet("/lookups", GetProjectLookupsAsync)
            .RequireAuthorization(Permissions.Project.ReadAll)
            .WithName("Project.GetLookups")
            .WithSummary("Get project form options")
            .WithDescription("Filter customer options by isDigitalTransformation, provinceId, status, and excludeDraft. Set excludeDraft=true to exclude DRAFT customers.")
            .Produces<AppResponse<ProjectLookupsResponse>>()
            .ProducesValidationProblem();

        group.MapGet("/status-counts", GetProjectStatusCountsAsync)
            .RequireAuthorization(Permissions.Project.ReadAll)
            .WithName("Project.GetStatusCounts")
            .WithSummary("Count projects by lifecycle status")
            .Produces<AppResponse<ProjectStatusCountsResponse>>()
            .ProducesValidationProblem();

        group.MapGet("/dashboard", GetProjectDashboardAsync)
            .RequireAuthorization(Permissions.Project.ReadAll)
            .WithName("Project.GetDashboard")
            .WithSummary("Get project portfolio dashboard overview")
            .WithDescription("Return project KPI summary, industry breakdown, overall progress trend, portfolio financials, revenue-cost-profit trend, schedule health, and featured projects. Set isDigitalTransformation=true to also include recognized revenue grouped by province.")
            .Produces<AppResponse<ProjectDashboardResponse>>()
            .ProducesValidationProblem();

        group.MapGet("/{id}", GetProjectDetailsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetDetails")
            .WithSummary("Get project details, configuration, relationships and latest finance")
            .Produces<AppResponse<ProjectDetailResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateProjectAsync)
            .RequireAuthorization(Permissions.Project.Create)
            .WithName("Project.Create")
            .WithSummary("Create a project with its configuration")
            .WithDescription("Project code is auto-generated from the project name (unique, including soft-deleted projects) and is not accepted in the request.")
            .Accepts<CreateProjectCommand>("application/json")
            .Produces<AppResponse<CreateProjectResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateProjectAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.Update")
            .WithSummary("Update a project")
            .WithDescription("Project code is server-managed and cannot be updated. Send configuration or industryIds to update them. An empty industryIds array clears the links.")
            .Accepts<UpdateProjectCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/{id}/status", UpdateProjectStatusAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpdateStatus")
            .WithSummary("Update the lifecycle status of a project")
            .Accepts<UpdateProjectStatusCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/progress-reports", CreateProjectProgressReportAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.CreateProgressReport")
            .WithSummary("Record project progress")
            .Accepts<CreateProjectProgressReportCommand>("application/json")
            .Produces<AppResponse<ProjectProgressReportResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/progress-reports", GetProjectProgressReportsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProgressReports")
            .WithSummary("Get the project's progress reports")
            .Produces<AppResponse<IPaginate<ProjectProgressReportResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);


        group.MapGet("/{id}/finances", GetProjectFinancesAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectFinances")
            .WithSummary("Get the project finance history")
            .Produces<AppResponse<IPaginate<ProjectFinanceResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/finances/latest", GetLatestProjectFinanceAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetLatestProjectFinance")
            .WithSummary("Get the latest project finance snapshot")
            .Produces<AppResponse<ProjectFinanceResponse?>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/products", GetProjectProductsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectProducts")
            .WithSummary("Get legacy project product links")
            .WithDescription("Historical product links. See the SaaS subscriptions endpoint for current subscription assignments.")
            .Produces<AppResponse<List<ProjectProductResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/products", () =>
                AppResponse.Fail(MessageConstants.Project.LegacyProductLinksReadOnly, statusCode: HttpStatusCode.Gone).ToResult())
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpdateProjectProducts")
            .WithSummary("Retired project product write endpoint")
            .Produces<AppResponse>(StatusCodes.Status410Gone);

        group.MapGet("/{id}/saas-subscriptions", GetProjectSaasSubscriptionsAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetSaasSubscriptions")
            .WithSummary("Get project SaaS subscriptions")
            .WithDescription("Set available=true to list unassigned subscriptions registered to the project's customer.")
            .Produces<AppResponse<List<ProjectSaasSubscriptionResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/saas-subscriptions", UpdateProjectSaasSubscriptionsAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpdateSaasSubscriptions")
            .WithSummary("Replace project SaaS subscription assignments")
            .WithDescription("Send expectedProjectRevision and subscriptionIds. An empty array removes all assignments.")
            .Accepts<UpdateProjectSaasSubscriptionsCommand>("application/json")
            .Produces<AppResponse<ProjectDossierMutationResponse>>()
            .Produces(StatusCodes.Status400BadRequest)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/partners", GetProjectPartnersAsync)
            .RequireAuthorization(Permissions.Project.Read)
            .WithName("Project.GetProjectPartners")
            .WithSummary("Get links to project partners")
            .Produces<AppResponse<List<ProjectPartnerResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}/partners", UpdateProjectPartnersAsync)
            .RequireAuthorization(Permissions.Project.Update)
            .WithName("Project.UpdateProjectPartners")
            .WithSummary("Replace links to project partners")
            .Accepts<UpdateProjectPartnersCommand>("application/json")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteProjectAsync)
            .RequireAuthorization(Permissions.Project.Delete)
            .WithName("Project.Delete")
            .WithSummary("Soft-delete a project")
            .WithDescription("Delete by project ID. No expectedProjectRevision is required; deletion applies to the current project under a row lock.")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        MapProjectBaseRoutes(group);
        MapProjectDossierRoutes(group);
        return endpoint;
    }

    private static async Task<IResult> GetProjectsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] string? status = null,
        [FromQuery] string? scheduleStatus = null,
        [FromQuery] ulong? managerUserId = null,
        [FromQuery] ulong? customerPartnerId = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] bool? hasOpportunity = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] ulong? salesUserId = null,
        [FromQuery] int? year = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc",
        [FromQuery] decimal? minContractRevenue = null,
        [FromQuery] decimal? maxContractRevenue = null,
        [FromQuery] decimal? minContractValue = null,
        [FromQuery] decimal? maxContractValue = null)
    {
        var response = await mediator.Send(new GetProjectsQuery
        {
            Q = q,
            Status = status,
            ScheduleStatus = scheduleStatus,
            ManagerUserId = managerUserId,
            CustomerPartnerId = customerPartnerId,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            HasOpportunity = hasOpportunity,
            IndustryId = industryId,
            SalesUserId = salesUserId,
            Year = year,
            AsOfDate = asOfDate,
            Currency = currency,
            FromDate = fromDate,
            ToDate = toDate,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir,
            MinContractRevenue = minContractRevenue,
            MaxContractRevenue = maxContractRevenue,
            MinContractValue = minContractValue,
            MaxContractValue = maxContractValue
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectDetailsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectDetailsQuery { Id = id }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectStatusCountsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] string? scheduleStatus = null,
        [FromQuery] ulong? managerUserId = null,
        [FromQuery] ulong? customerPartnerId = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] ulong? salesUserId = null,
        [FromQuery] int? year = null,
        [FromQuery] DateOnly? asOfDate = null,
        [FromQuery] string? currency = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] decimal? minContractValue = null,
        [FromQuery] decimal? maxContractValue = null)
    {
        var response = await mediator.Send(new GetProjectStatusCountsQuery
        {
            Q = q,
            ScheduleStatus = scheduleStatus,
            ManagerUserId = managerUserId,
            CustomerPartnerId = customerPartnerId,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            IndustryId = industryId,
            SalesUserId = salesUserId,
            Year = year,
            AsOfDate = asOfDate,
            Currency = currency,
            FromDate = fromDate,
            ToDate = toDate,
            MinContractValue = minContractValue,
            MaxContractValue = maxContractValue
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectLookupsAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] string? status = null,
        [FromQuery] bool? excludeDraft = null)
    {
        var response = await mediator.Send(new GetProjectLookupsQuery
        {
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            Status = status,
            ExcludeDraft = excludeDraft
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectDashboardAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] DashboardPeriodType? periodType = null,
        [FromQuery] bool allTime = false,
        [FromQuery] int? year = null,
        [FromQuery] int? quarter = null,
        [FromQuery] int? month = null,
        [FromQuery] DateOnly? specificDay = null,
        [FromQuery] DateOnly? fromDate = null,
        [FromQuery] DateOnly? toDate = null,
        [FromQuery] ulong? industryId = null,
        [FromQuery] ulong? customerPartnerId = null,
        [FromQuery] bool? isDigitalTransformation = null,
        [FromQuery] ulong? provinceId = null,
        [FromQuery] ulong? managerUserId = null,
        [FromQuery] ulong? salesUserId = null,
        [FromQuery] string? featuredTab = null,
        [FromQuery] int featuredLimit = 12,
        [FromQuery] string? currency = null)
    {
        var response = await mediator.Send(new GetProjectDashboardQuery
        {
            Q = q,
            PeriodType = periodType,
            AllTime = allTime,
            Year = year,
            Quarter = quarter,
            Month = month,
            SpecificDay = specificDay,
            FromDate = fromDate,
            ToDate = toDate,
            IndustryId = industryId,
            CustomerPartnerId = customerPartnerId,
            IsDigitalTransformation = isDigitalTransformation,
            ProvinceId = provinceId,
            ManagerUserId = managerUserId,
            SalesUserId = salesUserId,
            FeaturedTab = featuredTab,
            FeaturedLimit = featuredLimit,
            Currency = currency
        }, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProjectAsync(
        [FromBody] CreateProjectCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.Result
            ? Results.CreatedAtRoute("Project.GetDetails", new { id = response.Data!.Id }, response)
            : response.ToResult();
    }

    private static async Task<IResult> UpdateProjectAsync(
        [FromRoute] ulong id, [FromBody] UpdateProjectCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProjectStatusAsync(
        [FromRoute] ulong id, [FromBody] UpdateProjectStatusCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> CreateProjectProgressReportAsync(
        [FromRoute] ulong id, [FromBody] CreateProjectProgressReportCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectProgressReportsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetProjectProgressReportsQuery
        {
            Id = id,
            Page = page,
            PageSize = pageSize
        }, cancellationToken);
        return response.ToResult();
    }


    private static async Task<IResult> GetProjectFinancesAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetProjectFinancesQuery { Id = id, Page = page, PageSize = pageSize },
            cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetLatestProjectFinanceAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken, [FromQuery] DateOnly? asOfDate = null)
    {
        var response = await mediator.Send(new GetLatestProjectFinanceQuery { Id = id, AsOfDate = asOfDate },
            cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectProductsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectProductsQuery { Id = id },
            cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectSaasSubscriptionsAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken, [FromQuery] bool available = false)
    {
        var response = await mediator.Send(new GetProjectSaasSubscriptionsQuery(id, available), cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProjectSaasSubscriptionsAsync(
        [FromRoute] ulong id, [FromBody] UpdateProjectSaasSubscriptionsCommand request,
        IMediator mediator, CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> GetProjectPartnersAsync(
        [FromRoute] ulong id, IMediator mediator, CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetProjectPartnersQuery { Id = id },
            cancellationToken);
        return response.ToResult();
    }

    private static async Task<IResult> UpdateProjectPartnersAsync(
        [FromRoute] ulong id, [FromBody] UpdateProjectPartnersCommand request,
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
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ix_project_phases_project_id_code" or "ix_project_phases_project_id_sequence"
        })
        {
            return AppResponse.Fail(MessageConstants.Project.PhaseConflict, statusCode: HttpStatusCode.Conflict).ToResult();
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
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.UniqueViolation or PostgresErrorCodes.ForeignKeyViolation })
        {
            return AppResponse.Fail("Hồ sơ trùng số, đang được tham chiếu hoặc có liên kết không hợp lệ. Hãy tải lại dữ liệu trước khi lưu.",
                statusCode: HttpStatusCode.Conflict).ToResult();
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        { SqlState: PostgresErrorCodes.CheckViolation })
        {
            return AppResponse.Fail("Dữ liệu hồ sơ không đáp ứng ràng buộc nghiệp vụ.").ToResult();
        }
    }
}
