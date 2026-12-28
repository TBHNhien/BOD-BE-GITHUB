using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Aop.Commands.CreateAopDocument;
using Application.Handlers.Aop.Commands.DeleteAopDocument;
using Application.Handlers.Aop.Commands.SaveAopPlan;
using Application.Handlers.Aop.Commands.UpdateAopDocument;
using Application.Handlers.Aop.Commands.UploadAopDocuments;
using Application.Handlers.Aop.DTOs;
using Application.Handlers.Aop.Queries.DownloadAopDocumentFile;
using Application.Handlers.Aop.Queries.GetAopDocuments;
using Application.Handlers.Aop.Queries.GetAopLookups;
using Application.Handlers.Aop.Queries.GetAopPlan;
using Application.Handlers.Aop.Queries.GetAopReport;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Net.Http.Headers;
using Npgsql;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AopEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/v1/aop")
            .WithTags("AOP")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .AddEndpointFilter(HandlePersistenceErrorsAsync);

        group.MapGet("/lookups", GetLookupsAsync)
            .RequireAuthorization($"{Permissions.Aop.Read}|{Permissions.Aop.ReportRead}")
            .WithName("Aop.GetLookups")
            .WithSummary("Get AOP expense categories (shared company_expense_categories) and 3 revenue sources")
            .Produces<AppResponse<AopLookupsResponse>>()
            .ProducesValidationProblem();

        group.MapGet("/plans", GetPlanAsync)
            .RequireAuthorization(Permissions.Aop.Read)
            .WithName("Aop.GetPlan")
            .WithSummary("Get AOP plan for editing (returns 12 empty months if not yet created)")
            .Produces<AppResponse<AopPlanResponse>>()
            .ProducesValidationProblem();

        group.MapPut("/plans/{year:int}", SavePlanAsync)
            .RequireAuthorization(Permissions.Aop.Update)
            .WithName("Aop.SavePlan")
            .WithSummary("Atomically create or update 12 months of an annual AOP plan (3 revenue sources, expenses, notes)")
            .Accepts<SaveAopPlanPayload>("application/json")
            .Produces<AppResponse<AopPlanResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/report", GetReportAsync)
            .RequireAuthorization(Permissions.Aop.ReportRead)
            .WithName("Aop.GetReport")
            .WithSummary("Get pre-calculated AOP report by year or by specific month")
            .Produces<AppResponse<AopReportResponse>>()
            .ProducesValidationProblem();

        // Monthly AOP documents (mirrors Project document 2-step flow: stage private files -> CRUD documents)
        group.MapPost("/plans/{year:int}/months/{month:int}/document-files", UploadDocumentsAsync)
            .RequireAuthorization(Permissions.Aop.Update)
            .DisableAntiforgery()
            .WithMetadata(new RequestSizeLimitAttribute(AopConstants.MaxFileSizeBytes * AopConstants.MaxFilesPerUploadBatch + 10L * 1024 * 1024))
            .WithName("Aop.UploadDocuments")
            .WithSummary("Stage private files for a specific AOP month (max 10 files, 20 MB each; idempotent by operationId)")
            .Accepts<UploadAopDocumentsCommand>("multipart/form-data")
            .Produces<AppResponse<AopDocumentUploadResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status413PayloadTooLarge);

        group.MapGet("/plans/{year:int}/documents", GetDocumentsAsync)
            .RequireAuthorization($"{Permissions.Aop.ReportRead}|{Permissions.Aop.Read}")
            .WithName("Aop.GetDocuments")
            .WithSummary("List AOP documents for a year, optionally filtered by month (1..12)")
            .Produces<AppResponse<List<AopDocumentDto>>>()
            .ProducesValidationProblem();

        group.MapPost("/plans/{year:int}/months/{month:int}/documents", CreateDocumentAsync)
            .RequireAuthorization(Permissions.Aop.Update)
            .WithName("Aop.CreateDocument")
            .WithSummary("Attach a staged private file to an AOP month")
            .Accepts<CreateAopDocumentCommand>("application/json")
            .Produces<AppResponse<AopDocumentDto>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPatch("/plans/{year:int}/documents/{documentId}", UpdateDocumentAsync)
            .RequireAuthorization(Permissions.Aop.Update)
            .WithName("Aop.UpdateDocument")
            .WithSummary("Update AOP document metadata (group/month) or replace its staged file")
            .Accepts<UpdateAopDocumentCommand>("application/json")
            .Produces<AppResponse<AopDocumentDto>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/plans/{year:int}/documents/{documentId}", DeleteDocumentAsync)
            .RequireAuthorization(Permissions.Aop.Update)
            .WithName("Aop.DeleteDocument")
            .WithSummary("Delete an AOP document and its private file")
            .Produces<AppResponse>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/plans/{year:int}/document-files/{fileId}/download", DownloadDocumentFileAsync)
            .RequireAuthorization($"{Permissions.Aop.ReportRead}|{Permissions.Aop.Read}")
            .WithName("Aop.DownloadDocumentFile")
            .WithSummary("Preview (inline) or download a private AOP document file")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf", additionalContentTypes:
                ["image/png", "image/jpeg", "application/msword", "application/vnd.ms-excel",
                 "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                 "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                 "text/csv", "text/plain"])
            .Produces(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetLookupsAsync(
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] int year) =>
        (await mediator.Send(new GetAopLookupsQuery(year), cancellationToken)).ToResult(httpContext);

    private static async Task<IResult> GetPlanAsync(
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] int year) =>
        (await mediator.Send(new GetAopPlanQuery(year), cancellationToken)).ToResult(httpContext);

    private static async Task<IResult> SavePlanAsync(
        [FromRoute] int year,
        [FromBody] SaveAopPlanPayload? payload,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (payload == null)
        {
            return AppResponse.Fail(
                "Thiếu dữ liệu kế hoạch (payload).",
                statusCode: HttpStatusCode.BadRequest).ToResult(httpContext);
        }

        var result = await mediator.Send(new SaveAopPlanCommand { Year = year, Payload = payload }, cancellationToken);
        return result.ToResult(httpContext);
    }

    private static async Task<IResult> GetReportAsync(
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] int year,
        [FromQuery] string period = "year",
        [FromQuery] int? month = null) =>
        (await mediator.Send(new GetAopReportQuery(year, period, month), cancellationToken)).ToResult(httpContext);

    private static async Task<IResult> UploadDocumentsAsync(
        [FromRoute] int year,
        [FromRoute] int month,
        [FromForm] UploadAopDocumentsCommand request,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        if (request.Files != null)
        {
            foreach (var file in request.Files)
            {
                if (file.Length > AopConstants.MaxFileSizeBytes)
                {
                    return AppResponse.Fail(
                        $"File '{Path.GetFileName(file.FileName)}' vượt quá giới hạn 20 MB.",
                        statusCode: HttpStatusCode.RequestEntityTooLarge).ToResult(httpContext);
                }
            }
        }

        request.Year = year;
        request.Month = month;
        return (await mediator.Send(request, cancellationToken)).ToResult(httpContext);
    }

    private static async Task<IResult> GetDocumentsAsync(
        [FromRoute] int year,
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] int? month = null) =>
        (await mediator.Send(new GetAopDocumentsQuery(year, month), cancellationToken)).ToResult(httpContext);

    private static async Task<IResult> CreateDocumentAsync(
        [FromRoute] int year,
        [FromRoute] int month,
        [FromBody] CreateAopDocumentCommand request,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.Year = year;
        request.Month = month;
        return (await mediator.Send(request, cancellationToken)).ToResult(httpContext);
    }

    private static async Task<IResult> UpdateDocumentAsync(
        [FromRoute] int year,
        [FromRoute] ulong documentId,
        [FromBody] UpdateAopDocumentCommand request,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.Year = year;
        request.DocumentId = documentId;
        return (await mediator.Send(request, cancellationToken)).ToResult(httpContext);
    }

    private static async Task<IResult> DeleteDocumentAsync(
        [FromRoute] int year,
        [FromRoute] ulong documentId,
        HttpContext httpContext,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteAopDocumentCommand(year, documentId), cancellationToken)).ToResult(httpContext);

    private static async Task<IResult> DownloadDocumentFileAsync(
        [FromRoute] int year,
        [FromRoute] ulong fileId,
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] bool download = false)
    {
        var file = await mediator.Send(new DownloadAopDocumentFileQuery(year, fileId), cancellationToken);
        if (file == null)
            return Results.NotFound();

        if (download || !file.CanPreview)
            return Results.File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(file.FileName);
        httpContext.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
        return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
    }

    // Two users creating the same year plan concurrently: the second insert hits unique (company_code, year) and gets 409.
    private static async ValueTask<object?> HandlePersistenceErrorsAsync(
        EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        try
        {
            return await next(context);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_aop_plans_company_code_year" })
        {
            return AppResponse.Fail(
                "Kế hoạch năm này vừa được người khác tạo. Vui lòng tải lại trước khi lưu.",
                statusCode: HttpStatusCode.Conflict).ToResult(context.HttpContext);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
               { SqlState: PostgresErrorCodes.UniqueViolation, ConstraintName: "ix_aop_plan_documents_file_attachment_id" })
        {
            return AppResponse.Fail(
                "File này đã được gắn vào một hồ sơ khác.",
                statusCode: HttpStatusCode.Conflict).ToResult(context.HttpContext);
        }
    }
}
