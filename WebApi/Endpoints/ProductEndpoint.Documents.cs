using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.Commands.CreateProductDocument;
using Application.Handlers.Products.Commands.DeleteProductDocument;
using Application.Handlers.Products.Commands.ImportProductDocumentsFromCompany;
using Application.Handlers.Products.Commands.UpdateProductDocument;
using Application.Handlers.Products.Commands.UploadProductDocuments;
using Application.Handlers.Products.DTOs;
using Application.Handlers.Products.Queries.DownloadProductDocument;
using Application.Handlers.Products.Queries.GetProductDocumentDetails;
using Application.Handlers.Products.Queries.GetProductDocumentDownloadUrl;
using Application.Handlers.Products.Queries.GetProductDocuments;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public partial class ProductEndpoint
{
    private static void MapProductDocumentRoutes(RouteGroupBuilder group)
    {
        group.MapGet("/{id}/documents", GetProductDocumentsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetDocuments")
            .WithSummary("List product documents")
            .WithDescription("Returns product documents (optionally filtered by type: INTRODUCTION or CONTRACT_TEMPLATE).")
            .Produces<AppResponse<List<ProductDocumentResponse>>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/documents/{documentId}", GetProductDocumentDetailsAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetDocument")
            .WithSummary("Get product document details")
            .Produces<AppResponse<ProductDocumentResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/documents", CreateProductDocumentAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.CreateDocument")
            .WithSummary("Create a product document from a staged private file")
            .WithDescription("Attach a private file previously uploaded via POST /api/products/{id}/document-files.")
            .Accepts<CreateProductDocumentCommand>("application/json")
            .Produces<AppResponse<ProductDocumentResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPost("/{id}/documents/from-company", ImportProductDocumentsFromCompanyAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.ImportDocumentsFromCompany")
            .WithSummary("Copy one or more manual company documents into a product")
            .WithDescription("Copies selected MANUAL company documents (server-side on Azure Blob Storage, no SharePoint) into product private storage and attaches them as product documents.")
            .Accepts<ImportProductDocumentsFromCompanyCommand>("application/json")
            .Produces<AppResponse<List<ProductDocumentResponse>>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status400BadRequest)
            .ProducesProblem(StatusCodes.Status403Forbidden)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPatch("/{id}/documents/{documentId}", UpdateProductDocumentAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.UpdateDocument")
            .WithSummary("Update product document metadata or replace its file")
            .WithDescription("Update document metadata or replace its file with another private file uploaded to the same product.")
            .Accepts<UpdateProductDocumentCommand>("application/json")
            .Produces<AppResponse<ProductDocumentResponse>>()
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapDelete("/{id}/documents/{documentId}", DeleteProductDocumentAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.DeleteDocument")
            .WithSummary("Soft-delete a product document")
            .Produces(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/document-files", UploadProductDocumentsAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .DisableAntiforgery()
            .WithName("Product.UploadDocuments")
            .WithSummary("Stage private files for a product (max 10 files, 20 MB each)")
            .WithDescription("Supports PDF, DOC/DOCX, XLS/XLSX, PPT/PPTX, PNG/JPG/WEBP/GIF/SVG, MP4, CSV. OperationId makes retries idempotent; attach files separately to create or update a document.")
            .Accepts<UploadProductDocumentsCommand>("multipart/form-data")
            .Produces<AppResponse<ProductDocumentUploadResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound)
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapGet("/{id}/document-files/{fileId}/download-url", GetProductDocumentDownloadUrlAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.GetDocumentDownloadUrl")
            .WithSummary("Get direct download or inline preview SAS URL for a product document file")
            .WithDescription("Returns a short-lived Azure Blob Read SAS URL (Mode=DIRECT_URL) when Azure Blob Storage is configured, or Mode=FILE_STREAM with fallbackFileUrl otherwise. Pass inline=true for in-browser preview.")
            .Produces<AppResponse<ProductDocumentDownloadUrlResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}/document-files/{fileId}/download", DownloadProductDocumentAsync)
            .RequireAuthorization(Permissions.Product.Read)
            .WithName("Product.DownloadDocument")
            .WithSummary("Download a private product document file")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("/{id}/logo", UploadProductLogoAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .DisableAntiforgery()
            .WithName("Product.UploadLogo")
            .WithSummary("Upload or replace a product logo image (PNG/JPG/WEBP/GIF, max 5MB)")
            .Produces<AppResponse<EntityLogoUploadResult>>(StatusCodes.Status200OK);

        group.MapDelete("/{id}/logo", DeleteProductLogoAsync)
            .RequireAuthorization(Permissions.Product.Update)
            .WithName("Product.DeleteLogo")
            .WithSummary("Remove the logo of a product");

        group.MapGet("/{id}/logo", GetProductLogoAsync)
            .RequireAuthorization()
            .WithName("Product.GetLogo")
            .WithSummary("Stream the logo image of a product");
    }

    private static async Task<IResult> GetProductDocumentsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] ProductDocumentType? type = null) =>
        (await mediator.Send(new GetProductDocumentsQuery { ProductId = id, Type = type }, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductDocumentDetailsAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong documentId,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new GetProductDocumentDetailsQuery { ProductId = id, DocumentId = documentId }, cancellationToken)).ToResult();

    private static async Task<IResult> CreateProductDocumentAsync(
        [FromRoute] ulong id,
        [FromBody] CreateProductDocumentCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> ImportProductDocumentsFromCompanyAsync(
        [FromRoute] ulong id,
        [FromBody] ImportProductDocumentsFromCompanyCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> UpdateProductDocumentAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong documentId,
        [FromBody] UpdateProductDocumentCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        request.DocumentId = documentId;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> DeleteProductDocumentAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong documentId,
        IMediator mediator,
        CancellationToken cancellationToken) =>
        (await mediator.Send(new DeleteProductDocumentCommand { ProductId = id, DocumentId = documentId }, cancellationToken)).ToResult();

    private static async Task<IResult> UploadProductDocumentsAsync(
        [FromRoute] ulong id,
        [FromForm] UploadProductDocumentsCommand request,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        request.ProductId = id;
        return (await mediator.Send(request, cancellationToken)).ToResult();
    }

    private static async Task<IResult> GetProductDocumentDownloadUrlAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong fileId,
        IMediator mediator,
        CancellationToken cancellationToken,
        [FromQuery] bool inline = false) =>
        (await mediator.Send(
            new GetProductDocumentDownloadUrlQuery { ProductId = id, FileId = fileId, Inline = inline },
            cancellationToken)).ToResult();

    private static async Task<IResult> DownloadProductDocumentAsync(
        [FromRoute] ulong id,
        [FromRoute] ulong fileId,
        IMediator mediator,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new DownloadProductDocumentQuery { ProductId = id, FileId = fileId }, cancellationToken);
        if (!response.Result || response.Data == null)
            return response.ToResult();

        var file = response.Data;
        return Results.File(file.Stream!, file.ContentType ?? "application/octet-stream", file.FileName);
    }

    private static async Task<IResult> UploadProductLogoAsync(
        [FromRoute] ulong id,
        IFormFile file,
        IEntityLogoService logoService,
        CancellationToken cancellationToken) =>
        (await logoService.UploadProductLogoAsync(id, file, cancellationToken)).ToResult();

    private static async Task<IResult> DeleteProductLogoAsync(
        [FromRoute] ulong id,
        IEntityLogoService logoService,
        CancellationToken cancellationToken) =>
        (await logoService.DeleteProductLogoAsync(id, cancellationToken)).ToResult();

    private static async Task<IResult> GetProductLogoAsync(
        [FromRoute] ulong id,
        IEntityLogoService logoService,
        HttpContext httpContext,
        CancellationToken cancellationToken)
    {
        var file = await logoService.GetProductLogoStreamAsync(id, cancellationToken);
        if (file == null) return Results.NotFound();
        httpContext.Response.Headers.CacheControl = "private, max-age=3600";
        return Results.File(file.Stream, file.ContentType, enableRangeProcessing: true);
    }
}
