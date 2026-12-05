using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.MonthlyMetrics.Commands.UpsertMonthlyMetricSheet;
using Application.Handlers.MonthlyMetrics.DTOs;
using Application.Handlers.MonthlyMetrics.Queries.GetMonthlyMetricSheets;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class MonthlyMetricEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/monthly-metrics")
            .WithTags("Monthly Metrics")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("", GetSheetsAsync)
            .RequireAuthorization(Permissions.MonthlyMetric.ReadAll)
            .WithName("MonthlyMetric.GetSheets")
            .WithSummary("List manually entered monthly figures")
            .WithDescription("Returns one sheet per month and section between from and to, both the first day of a month. A month or a figure that is absent has not been entered. Sections: FINANCE, BALANCE_SHEET, CASH_FUND, HR_METRICS, HIRING_PLAN, PERSONNEL_COST, SAAS_COST.")
            .Produces<AppResponse<List<MonthlyMetricSheetResponse>>>()
            .ProducesValidationProblem();

        group.MapPut("/{periodStart}/{section}", UpsertSheetAsync)
            .RequireAuthorization(Permissions.MonthlyMetric.Update)
            .WithName("MonthlyMetric.UpsertSheet")
            .WithSummary("Save one section of one month")
            .WithDescription("Replaces every figure of the section. A figure that is omitted or null is cleared, which is different from 0. Sending no figure, no notes and no closing status returns the section to not entered.")
            .Produces<AppResponse<MonthlyMetricSheetResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        return endpoint;
    }

    private static async Task<IResult> GetSheetsAsync(
        IMediator mediator, CancellationToken cancellationToken,
        [FromQuery] DateOnly from, [FromQuery] DateOnly to, [FromQuery] MonthlyMetricSection? section = null) =>
        (await mediator.Send(new GetMonthlyMetricSheetsQuery(from, to, section), cancellationToken)).ToResult();

    private static async Task<IResult> UpsertSheetAsync(
        [FromRoute] DateOnly periodStart, [FromRoute] MonthlyMetricSection section,
        [FromBody] UpsertMonthlyMetricSheetCommand request, IMediator mediator, CancellationToken cancellationToken)
    {
        request.PeriodStart = periodStart;
        request.Section = section;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    // Two users saving the same new section at once: the second insert loses and is asked to retry.
    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_monthly_metric_sheets_period_start_section" })
        {
            return AppResponse.Fail(MessageConstants.Http.DuplicateData, statusCode: HttpStatusCode.Conflict).ToResult();
        }
    }
}
