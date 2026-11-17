using Application.Handlers.FileAttachments.Commands.GenerateImageThumbnails;
using Application.Handlers.FileAttachments.Commands;
using Application.Handlers.FileAttachments.Commands.UploadBase64Files;
using Application.Handlers.FileAttachments.Commands.UploadFiles;
using Application.Handlers.FileAttachments.Queries.DownloadFileBase64;
using Application.Handlers.FileAttachments.Queries.DownloadFileStream;
using Application.Handlers.FileAttachments.Queries.GetFileUrl;
using Application.Handlers.FileAttachments.Queries;
using Application.Handlers.FileAttachments.Queries.GetProxyFileUrl;
using Application.Common.Models;
using Mapster;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class FileAttachmentEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/files")
            .WithTags("Files");

        group.MapPost("", UploadFilesAsync)
            .DisableAntiforgery()
            .WithName("UploadFiles")
            .WithSummary("Upload files")
            .WithDescription("Upload files from a multipart form body.")
            .Accepts<UploadFilesCommand>("multipart/form-data")
            .Produces<AppResponse<List<FileAttachmentResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapPost("/base64", UploadBase64FilesAsync)
            .WithName("UploadBase64Files")
            .WithSummary("Upload base64 files")
            .WithDescription("Upload files from base64 encoded payloads.")
            .Accepts<UploadBase64FilesCommand>("application/json")
            .Produces<AppResponse<List<FileAttachmentResponse>>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/download", DownloadFileAsync)
            .WithName("DownloadFile")
            .WithSummary("Download file stream")
            .WithDescription("Download a file as stream by file attachment id.")
            .Produces(StatusCodes.Status200OK, contentType: "application/octet-stream")
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapGet("/base64", DownloadBase64FileAsync)
            .WithName("DownloadBase64File")
            .WithSummary("Download base64 file")
            .WithDescription("Download a file as base64 content by file attachment id.")
            .Produces<AppResponse<DownloadFileResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status404NotFound);

        group.MapPost("/thumbnails", GenerateImageThumbnailsAsync)
            .RequireAuthorization()
            .WithName("GenerateImageThumbnails")
            .WithSummary("Generate image thumbnails")
            .WithDescription("Generate thumbnails for files by ids or for all pending files.")
            .Accepts<GenerateImageThumbnailsCommand>("application/json")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{id}/url", GetFileUrlAsync)
            .WithName("GetFileUrl")
            .WithSummary("Get file URL")
            .WithDescription("Get public file and thumbnail URLs by file attachment id.")
            .Produces<AppResponse<GetFileUrlResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem(StatusCodes.Status400BadRequest);

        group.MapGet("/{*filePath}", ProxyFileAsync)
            .WithName("ProxyFile")
            .WithSummary("Proxy file url")
            .WithDescription("Redirects to the actual file URL securely.")
            .Produces(StatusCodes.Status302Found)
            .Produces(StatusCodes.Status404NotFound)
            .AllowAnonymous()
            .ExcludeFromDescription();

        return endpoint;
    }

    private static async Task<IResult> ProxyFileAsync([AsParameters] GetProxyFileUrlQuery request, IMediator mediator)
    {
        var finalUrl = await mediator.Send(request);

        if (string.IsNullOrWhiteSpace(finalUrl)) return Results.NotFound();

        return Results.Redirect(finalUrl, false); 
    }

    private static async Task<IResult> UploadFilesAsync([FromForm] UploadFilesCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return AppResponse<List<FileAttachmentResponse>>.Success(response.Adapt<List<FileAttachmentResponse>>()).ToResult();
    }

    private static async Task<IResult> UploadBase64FilesAsync([FromBody] UploadBase64FilesCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return AppResponse<List<FileAttachmentResponse>>.Success(response.Adapt<List<FileAttachmentResponse>>()).ToResult();
    }

    private static async Task<IResult> DownloadFileAsync([AsParameters] DownloadFileStreamQuery request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        if (response != null)
            return Results.File(response.Stream ?? Stream.Null, response.ContentType ?? string.Empty, response.FileName);

        return Results.NotFound();
    }

    private static async Task<IResult> DownloadBase64FileAsync([AsParameters] DownloadFileBase64Query request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        if (response != null)
            return AppResponse<DownloadFileResponse>.Success(response).ToResult();

        return Results.NotFound();
    }

    private static async Task<IResult> GenerateImageThumbnailsAsync([FromBody] GenerateImageThumbnailsCommand request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> GetFileUrlAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new GetFileUrlQuery
        {
            FileAttachmentId = id
        });

        if (response != null)
            return AppResponse<GetFileUrlResponse>.Success(response).ToResult();

        return Results.NotFound();
    }
}
