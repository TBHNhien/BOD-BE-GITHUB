using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Handlers.AccountingDocuments.Queries.GetExecutiveAccountingDocuments;
using Application.Handlers.Dashboard.DTOs;
using Application.Handlers.Dashboard.Queries.GetExecutiveCustomerSegments;
using Application.Handlers.Dashboard.Queries.GetExecutiveHrOverview;
using Application.Handlers.Dashboard.Queries.GetExecutiveManualEntries;
using Application.Handlers.Dashboard.Queries.GetExecutiveOverview;
using Application.Handlers.Dashboard.Queries.GetExecutivePortfolio;
using Application.Handlers.Hr.DTOs;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DashboardEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/dashboard/executive")
            .WithTags("Dashboard")
            .RequireAuthorization();

        group.MapGet("/overview", GetExecutiveOverviewAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveOverview")
            .WithSummary("Get executive overview")
            .WithDescription("Return financial performance, profit margin, monthly trend, and KPI summary.")
            .Produces<AppResponse<ExecutiveOverviewResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/portfolio", GetExecutivePortfolioAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutivePortfolio")
            .WithSummary("Get executive portfolio")
            .WithDescription("Return project pipeline, SaaS products, and featured partners. Optionally filter projects by isDigitalTransformation (true = DX projects only, false = regular projects only).")
            .Produces<AppResponse<ExecutivePortfolioResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/hr-overview", GetExecutiveHrOverviewAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveHrOverview")
            .WithSummary("Get executive HR overview and org chart")
            .WithDescription("Return headcount summary, new hires, resignations, department breakdown, and reporting org chart synced from HR System.")
            .Produces<AppResponse<ExecutiveHrOverviewResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/manual-entries", GetExecutiveManualEntriesAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveManualEntries")
            .WithSummary("Get the manually entered figures the dashboards read")
            .WithDescription("Return monthly sheets between from and to (both the first day of a month) together with all planned expenses, payment milestones and SaaS subscriptions. Uses the dashboard permission so viewers need no data-entry permission.")
            .Produces<AppResponse<ExecutiveManualEntriesResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/customer-segments", GetExecutiveCustomerSegmentsAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveCustomerSegments")
            .WithSummary("Get customer distribution by business segment")
            .WithDescription("Count distinct customers across Project and SaaS (saas_subscriptions) and distinct provinces across Digital Transformation projects.")
            .Produces<AppResponse<ExecutiveCustomerSegmentsResponse>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/accounting-documents", GetExecutiveAccountingDocumentsAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveAccountingDocuments")
            .WithSummary("Get accounting documents grouped by category for executive dashboard")
            .WithDescription("Returns accounting documents for the requested year (defaults to current year) grouped by category.")
            .Produces<AppResponse<List<AccountingDocumentCategoryGroupResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden);

        group.MapGet("/accounting-documents/{id}/file", GetExecutiveAccountingDocumentFileAsync)
            .RequireAuthorization(Permissions.Dashboard.ExecutiveRead)
            .WithName("GetExecutiveAccountingDocumentFile")
            .WithSummary("View or download an accounting document file from executive dashboard")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf", additionalContentTypes:
                ["image/png", "image/jpeg", "application/msword", "application/vnd.ms-excel",
                 "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                 "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"])
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetExecutiveManualEntriesAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] DateOnly from,
        [FromQuery] DateOnly to)
    {
        var result = await mediator.Send(new GetExecutiveManualEntriesQuery(from, to), cancellationToken);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutiveOverviewAsync(
        [AsParameters] GetExecutiveOverviewQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutivePortfolioAsync(
        [AsParameters] GetExecutivePortfolioQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutiveHrOverviewAsync(
        [AsParameters] GetExecutiveHrOverviewQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutiveCustomerSegmentsAsync(
        [AsParameters] GetExecutiveCustomerSegmentsQuery query,
        IMediator mediator,
        HttpContext context)
    {
        var result = await mediator.Send(query);
        return result.ToResult(context);
    }

    private static async Task<IResult> GetExecutiveAccountingDocumentsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] int? year = null)
    {
        var result = await mediator.Send(new GetExecutiveAccountingDocumentsQuery(year), cancellationToken);
        return result.ToResult(context);
    }

    private static Task<IResult> GetExecutiveAccountingDocumentFileAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] bool download = false) =>
        AccountingDocumentEndpoint.StreamDocumentFileAsync(id, download, mediator, context, cancellationToken);
}
