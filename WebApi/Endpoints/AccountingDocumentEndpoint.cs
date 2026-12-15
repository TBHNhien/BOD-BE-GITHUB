using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AccountingDocuments.Commands.CreateAccountingDocument;
using Application.Handlers.AccountingDocuments.Commands.DeleteAccountingDocument;
using Application.Handlers.AccountingDocuments.Commands.UpdateAccountingDocument;
using Application.Handlers.AccountingDocuments.DTOs;
using Application.Handlers.AccountingDocuments.Queries.DownloadAccountingDocumentFile;
using Application.Handlers.AccountingDocuments.Queries.GetAccountingDocuments;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Net.Http.Headers;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class AccountingDocumentEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection services) => services;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/accounting-documents")
            .WithTags("Accounting Documents")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("", GetDocumentsAsync)
            .RequireAuthorization(Permissions.AccountingDocument.ReadAll)
            .WithName("AccountingDocument.GetDocuments")
            .WithSummary("List accounting documents for data entry")
            .WithDescription("Defaults to the existing flat list. Use rootOnly=true for root documents, or parentDocumentId for direct children; do not combine both. hasChildren indicates any non-deleted direct child, regardless of the current filters.")
            .Produces<AppResponse<List<AccountingDocumentListItemResponse>>>()
            .ProducesValidationProblem();

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Create)
            .DisableAntiforgery()
            .WithName("AccountingDocument.Create")
            .WithSummary("Create an accounting document and upload its file")
            .WithDescription("Optionally set parentDocumentId to create a child of an existing accounting document. Omit it to create a standalone document.")
            .Accepts<CreateAccountingDocumentCommand>("multipart/form-data")
            .Produces<AppResponse<AccountingDocumentResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Update)
            .DisableAntiforgery()
            .WithName("AccountingDocument.Update")
            .WithSummary("Update an accounting document and optionally replace its file")
            .Accepts<UpdateAccountingDocumentCommand>("multipart/form-data")
            .Produces<AppResponse<AccountingDocumentResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.AccountingDocument.Delete)
            .WithName("AccountingDocument.Delete")
            .WithSummary("Soft-delete an accounting document")
            .WithDescription("Returns 409 when the document still has non-deleted child documents.")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/file", DownloadFileAsync)
            .RequireAuthorization(Permissions.AccountingDocument.ReadAll)
            .WithName("AccountingDocument.GetFile")
            .WithSummary("View or download the private file of an accounting document")
            .Produces(StatusCodes.Status200OK, contentType: "application/pdf", additionalContentTypes:
                ["image/png", "image/jpeg", "application/msword", "application/vnd.ms-excel",
                 "application/vnd.openxmlformats-officedocument.wordprocessingml.document",
                 "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet"])
            .Produces(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetDocumentsAsync(
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] int? year = null,
        [FromQuery] ulong? categoryId = null,
        [FromQuery] AccountingDocumentStatus? status = null,
        [FromQuery] string? search = null,
        [FromQuery] bool rootOnly = false,
        [FromQuery] ulong? parentDocumentId = null) =>
        (await mediator.Send(new GetAccountingDocumentsQuery(year, categoryId, status, search, rootOnly, parentDocumentId), cancellationToken)).ToResult();

    private static async Task<IResult> CreateAsync(
        [FromForm] CreateAccountingDocumentCommand request,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(request, cancellationToken)).ToResult();

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromForm] UpdateAccountingDocumentCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.Id = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteAccountingDocumentCommand { Id = id }, cancellationToken)).ToResult();

    private static Task<IResult> DownloadFileAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken,
        [FromQuery] bool download = false) =>
        StreamDocumentFileAsync(id, download, mediator, httpContext, cancellationToken);

    internal static async Task<IResult> StreamDocumentFileAsync(
        ulong id,
        bool download,
        IMediator mediator,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var file = await mediator.Send(new DownloadAccountingDocumentFileQuery(id), cancellationToken);
        if (file == null)
            return Results.NotFound();

        if (download || file.ContentType is not ("application/pdf" or "image/png" or "image/jpeg"))
            return Results.File(file.Stream, file.ContentType, file.FileName, enableRangeProcessing: true);

        var disposition = new ContentDispositionHeaderValue("inline");
        disposition.SetHttpFileName(file.FileName);
        httpContext.Response.Headers[HeaderNames.ContentDisposition] = disposition.ToString();
        return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
    }
}
