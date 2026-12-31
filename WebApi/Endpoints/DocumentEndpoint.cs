using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Documents.Commands.CancelSharePointSync;
using Application.Handlers.Documents.Commands.CommitDocumentUpload;
using Application.Handlers.Documents.Commands.CreateDocument;
using Application.Handlers.Documents.Commands.DeleteDocument;
using Application.Handlers.Documents.Commands.InitDocumentUpload;
using Application.Handlers.Documents.Commands.ResetSharePointConfig;
using Application.Handlers.Documents.Commands.SyncSharePointDocuments;
using Application.Handlers.Documents.Commands.ToggleSharePointSync;
using Application.Handlers.Documents.Commands.UpdateDocument;
using Application.Handlers.Documents.Commands.UpdateSharePointConfig;
using Application.Handlers.Documents.DTOs;
using Application.Handlers.Documents.Queries.DownloadDocumentFile;
using Application.Handlers.Documents.Queries.GetDocumentDetails;
using Application.Handlers.Documents.Queries.GetDocumentDownloadUrl;
using Application.Handlers.Documents.Queries.GetDocumentPreview;
using Application.Handlers.Documents.Queries.GetDocuments;
using Application.Handlers.Documents.Queries.GetDocumentSyncLogs;
using Application.Handlers.Documents.Queries.GetSharePointConfig;
using Application.Interfaces.Paginate;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DocumentEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/documents")
            .WithTags("Documents")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetListAsync)
            .RequireAuthorization(Permissions.Document.ReadAll)
            .WithName("Document.GetList")
            .WithSummary("Search and list accessible documents")
            .WithDescription("Returns paged documents visible to the current user access level. Supports folder subtree filtering, allowAiRead, source (MANUAL/SHAREPOINT), fileType, and Vietnamese text search.")
            .Produces<AppResponse<IPaginate<DocumentResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem();

        group.MapPost("/sync-sharepoint", SyncSharePointAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.SyncSharePoint")
            .WithSummary("Synchronize document folders and file metadata from SharePoint")
            .Produces<AppResponse<DocumentSyncResultDto>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status409Conflict)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapPost("/sync-sharepoint/cancel", CancelSharePointSyncAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.CancelSharePointSync")
            .WithSummary("Cancel a currently running SharePoint document sync")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/webhook/ensure", EnsureSharePointWebhookAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.EnsureSharePointWebhook")
            .WithSummary("Ensure or renew the Microsoft Graph webhook subscription for SharePoint documents")
            .Produces<AppResponse<SharePointWebhookSubscriptionInfo>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapGet("/sharepoint-config", GetSharePointConfigAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.GetSharePointConfig")
            .WithSummary("Get the effective SharePoint sync configuration (DB override or default config)")
            .Produces<AppResponse<SharePointConfigResponse>>(StatusCodes.Status200OK);

        group.MapPut("/sharepoint-config", UpdateSharePointConfigAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.UpdateSharePointConfig")
            .WithSummary("Update SharePoint sync target URL dynamically (overrides default config)")
            .Produces<AppResponse<SharePointConfigResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status502BadGateway);

        group.MapPatch("/sharepoint-config/toggle", ToggleSharePointSyncAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.ToggleSharePointSync")
            .WithSummary("Enable or disable SharePoint document sync and visibility")
            .WithDescription("When disabled, hides all SharePoint folders and documents from BOD and AI chat, cancels running syncs, clears pending webhook notifications, and deletes Microsoft Graph webhook subscriptions. When enabled, restores visibility, re-registers webhook subscriptions, and runs sync immediately.")
            .Produces<AppResponse<SharePointConfigResponse>>(StatusCodes.Status200OK);

        group.MapDelete("/sharepoint-config", ResetSharePointConfigAsync)
            .RequireAuthorization(Permissions.Document.Sync)
            .WithName("Document.ResetSharePointConfig")
            .WithSummary("Reset SharePoint sync target back to default server configuration")
            .Produces<AppResponse<SharePointConfigResponse>>(StatusCodes.Status200OK);

        group.MapGet("/sync-logs", GetSyncLogsAsync)
            .RequireAuthorization($"{Permissions.Document.Sync}|{Permissions.Document.ReadAll}")
            .WithName("Document.GetSyncLogs")
            .WithSummary("Get SharePoint document sync execution logs")
            .Produces<AppResponse<IPaginate<DocumentSyncLogResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization(Permissions.Document.Read)
            .WithName("Document.GetDetails")
            .WithSummary("Get document details")
            .Produces<AppResponse<DocumentResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/preview", GetPreviewAsync)
            .RequireAuthorization($"{Permissions.Document.Read}|{Permissions.Document.ReadAll}")
            .WithName("Document.GetPreview")
            .WithSummary("Get document preview URL (SharePoint embed preview or file stream fallback)")
            .WithDescription("Returns an embeddable SharePoint preview URL (Mode=EMBED_URL) when available so large files render directly in an iframe without proxying bytes through the server, or Mode=FILE_STREAM with fallbackFileUrl otherwise.")
            .Produces<AppResponse<DocumentPreviewResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/download-url", GetDownloadUrlAsync)
            .RequireAuthorization($"{Permissions.Document.Read}|{Permissions.Document.ReadAll}")
            .WithName("Document.GetDownloadUrl")
            .WithSummary("Get direct document download URL (SharePoint CDN URL or file stream fallback)")
            .WithDescription("Returns a short-lived pre-authenticated SharePoint download URL (Mode=DIRECT_URL) when available so browsers download large files directly without proxying through the server, or Mode=FILE_STREAM with fallbackFileUrl otherwise.")
            .Produces<AppResponse<DocumentDownloadUrlResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/file", DownloadFileAsync)
            .RequireAuthorization($"{Permissions.Document.Read}|{Permissions.Document.ReadAll}")
            .WithName("Document.GetFile")
            .WithSummary("Preview or download document file (Private Storage or SharePoint Graph stream)")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf", additionalContentTypes:
                ["application/vnd.openxmlformats-officedocument.presentationml.presentation",
                 "application/vnd.ms-powerpoint",
                 "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                 "application/msword",
                 "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                 "application/vnd.ms-excel",
                 "image/png", "image/jpeg", "image/webp", "video/mp4", "text/plain", "text/markdown"])
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/upload/init", InitDirectUploadAsync)
            .RequireAuthorization($"{Permissions.Document.Create}|{Permissions.Document.Update}")
            .WithName("Document.InitDirectUpload")
            .WithSummary("Initialize a direct upload to Azure Blob Storage via SAS URL (up to 1.5 GB)")
            .WithDescription("Returns a short-lived Write/Create SAS URL so the browser can upload large company documents directly to Azure Blob Storage without proxying through the API server.")
            .Produces<AppResponse<InitDocumentUploadResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status503ServiceUnavailable);

        group.MapPost("/upload/commit", CommitCreateDirectUploadAsync)
            .RequireAuthorization(Permissions.Document.Create)
            .WithName("Document.CommitCreateDirectUpload")
            .WithSummary("Commit a direct-uploaded Azure Blob file and create a manual company document")
            .Produces<AppResponse<DocumentResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}/upload/commit", CommitUpdateDirectUploadAsync)
            .RequireAuthorization(Permissions.Document.Update)
            .WithName("Document.CommitUpdateDirectUpload")
            .WithSummary("Commit a direct-uploaded Azure Blob file and replace the file of an existing manual company document")
            .Produces<AppResponse<DocumentResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.Document.Create)
            .DisableAntiforgery()
            .WithName("Document.Create")
            .WithSummary("Create a manual document and upload its private file (max 20 MB)")
            .Accepts<CreateDocumentCommand>("multipart/form-data")
            .Produces<AppResponse<DocumentResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.Document.Update)
            .DisableAntiforgery()
            .WithName("Document.Update")
            .WithSummary("Update document metadata and optionally replace file for manual documents")
            .Accepts<UpdateDocumentCommand>("multipart/form-data")
            .Produces<AppResponse<DocumentResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.Document.Delete)
            .WithName("Document.Delete")
            .WithSummary("Soft-delete a document")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetListAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] ulong? folderId = null,
        [FromQuery] bool includeSubFolders = true,
        [FromQuery] string? q = null,
        [FromQuery] string? fileType = null,
        [FromQuery] DocumentAccessLevel? accessLevel = null,
        [FromQuery] DocumentLanguage? language = null,
        [FromQuery] bool? allowAiRead = null,
        [FromQuery] DocumentSource? source = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize,
        [FromQuery] string sortBy = "updatedAt",
        [FromQuery] string sortDir = "desc")
    {
        var response = await mediator.Send(new GetDocumentsQuery
        {
            FolderId = folderId,
            IncludeSubFolders = includeSubFolders,
            Q = q,
            FileType = fileType,
            AccessLevel = accessLevel,
            Language = language,
            AllowAiRead = allowAiRead,
            Source = source,
            IsActive = isActive,
            Page = page,
            PageSize = pageSize,
            SortBy = sortBy,
            SortDir = sortDir
        }, cancellationToken);

        return response.ToResult(context);
    }

    private static async Task<IResult> SyncSharePointAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new SyncSharePointDocumentsCommand("MANUAL"), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CancelSharePointSyncAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new CancelSharePointSyncCommand(), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> EnsureSharePointWebhookAsync(
        ISharePointDocumentClient sharePointClient,
        ILogger<DocumentEndpoint> logger,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!await sharePointClient.IsWebhookConfiguredAsync(cancellationToken))
        {
            return AppResponse<SharePointWebhookSubscriptionInfo>.Fail(
                MessageConstants.Document.SharePointNotConfigured,
                statusCode: HttpStatusCode.BadRequest).ToResult(context);
        }

        try
        {
            var info = await sharePointClient.EnsureWebhookSubscriptionAsync(cancellationToken);
            return AppResponse<SharePointWebhookSubscriptionInfo>.Success(
                info,
                MessageConstants.MessageResponse.Success).ToResult(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Failed to ensure SharePoint webhook subscription.");
            return AppResponse<SharePointWebhookSubscriptionInfo>.Fail(
                ex.Message,
                statusCode: HttpStatusCode.BadGateway).ToResult(context);
        }
    }

    private static async Task<IResult> GetSharePointConfigAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetSharePointConfigQuery(), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateSharePointConfigAsync(
        [FromBody] UpdateSharePointConfigCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> ToggleSharePointSyncAsync(
        [FromBody] ToggleSharePointSyncCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> ResetSharePointConfigAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new ResetSharePointConfigCommand(), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetSyncLogsAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = AppConstants.DefaultPageSize)
    {
        var response = await mediator.Send(new GetDocumentSyncLogsQuery(page, pageSize), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetDocumentDetailsQuery(id), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetPreviewAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        var response = await mediator.Send(new GetDocumentPreviewQuery(id), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetDownloadUrlAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        context.Response.Headers.CacheControl = "private, no-store";
        var response = await mediator.Send(new GetDocumentDownloadUrlQuery(id), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DownloadFileAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] bool download = false)
    {
        var response = await mediator.Send(new DownloadDocumentFileQuery(id), cancellationToken);
        if (!response.Result || response.Data == null)
            return response.ToResult(context);

        var file = response.Data;
        var disposition = new ContentDispositionHeaderValue(download ? "attachment" : "inline");
        disposition.SetHttpFileName(file.FileName);
        context.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
        context.Response.Headers.CacheControl = "private, no-store";

        return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
    }

    private static async Task<IResult> InitDirectUploadAsync(
        [FromBody] InitDocumentUploadCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CommitCreateDirectUploadAsync(
        [FromBody] CommitDocumentUploadCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.DocumentId = null;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CommitUpdateDirectUploadAsync(
        [FromRoute] ulong id,
        [FromBody] CommitDocumentUploadCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.DocumentId = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateAsync(
        [FromForm] CreateDocumentCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromForm] UpdateDocumentCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DeleteDocumentCommand(id), cancellationToken);
        return response.ToResult(context);
    }
}
