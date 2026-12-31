using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.DocumentFolders.Commands.CreateDocumentFolder;
using Application.Handlers.DocumentFolders.Commands.DeleteDocumentFolder;
using Application.Handlers.DocumentFolders.Commands.UpdateDocumentFolder;
using Application.Handlers.DocumentFolders.DTOs;
using Application.Handlers.DocumentFolders.Queries.GetDocumentFolderDetails;
using Application.Handlers.DocumentFolders.Queries.GetDocumentFolders;
using Application.Handlers.DocumentFolders.Queries.GetDocumentFolderTree;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class DocumentFolderEndpoint : IEndpoint
{
    private const string FolderOrDocumentReadPolicy = $"{Permissions.DocumentFolder.ReadAll}|{Permissions.Document.ReadAll}";

    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/api/document-folders")
            .WithTags("Document Folders")
            .RequireAuthorization()
            .ProducesProblem(StatusCodes.Status401Unauthorized)
            .ProducesProblem(StatusCodes.Status403Forbidden);

        group.MapGet("/tree", GetTreeAsync)
            .RequireAuthorization(FolderOrDocumentReadPolicy)
            .WithName("DocumentFolder.GetTree")
            .WithSummary("Get hierarchical document folder tree with accessible document counts")
            .Produces<AppResponse<List<DocumentFolderTreeNodeResponse>>>(StatusCodes.Status200OK);

        group.MapGet("", GetListAsync)
            .RequireAuthorization(FolderOrDocumentReadPolicy)
            .WithName("DocumentFolder.GetList")
            .WithSummary("List accessible document folders")
            .Produces<AppResponse<List<DocumentFolderResponse>>>(StatusCodes.Status200OK);

        group.MapGet("/{id}", GetDetailsAsync)
            .RequireAuthorization($"{Permissions.DocumentFolder.Read}|{Permissions.Document.Read}")
            .WithName("DocumentFolder.GetDetails")
            .WithSummary("Get document folder details")
            .Produces<AppResponse<DocumentFolderResponse>>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapPost("", CreateAsync)
            .RequireAuthorization(Permissions.DocumentFolder.Create)
            .WithName("DocumentFolder.Create")
            .WithSummary("Create a document folder")
            .Accepts<CreateDocumentFolderCommand>("application/json")
            .Produces<AppResponse<DocumentFolderResponse>>(StatusCodes.Status201Created)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status409Conflict);

        group.MapPut("/{id}", UpdateAsync)
            .RequireAuthorization(Permissions.DocumentFolder.Update)
            .WithName("DocumentFolder.Update")
            .WithSummary("Update a document folder")
            .Accepts<UpdateDocumentFolderCommand>("application/json")
            .Produces<AppResponse<DocumentFolderResponse>>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapDelete("/{id}", DeleteAsync)
            .RequireAuthorization(Permissions.DocumentFolder.Delete)
            .WithName("DocumentFolder.Delete")
            .WithSummary("Soft-delete a document folder along with its subfolders and documents")
            .Produces<AppResponse>(StatusCodes.Status200OK)
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoint;
    }

    private static async Task<IResult> GetTreeAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] bool? isActive = null,
        [FromQuery] DocumentLanguage? language = null)
    {
        var response = await mediator.Send(new GetDocumentFolderTreeQuery(isActive, language), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetListAsync(
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken,
        [FromQuery] string? q = null,
        [FromQuery] bool? isActive = null,
        [FromQuery] ulong? parentId = null,
        [FromQuery] DocumentAccessLevel? accessLevel = null,
        [FromQuery] DocumentSource? source = null)
    {
        var response = await mediator.Send(new GetDocumentFoldersQuery(q, isActive, parentId, accessLevel, source), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> GetDetailsAsync(
        [FromRoute] ulong id,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new GetDocumentFolderDetailsQuery(id), cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> CreateAsync(
        [FromBody] CreateDocumentFolderCommand request,
        IMediator mediator,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(request, cancellationToken);
        return response.ToResult(context);
    }

    private static async Task<IResult> UpdateAsync(
        [FromRoute] ulong id,
        [FromBody] UpdateDocumentFolderCommand request,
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
        var response = await mediator.Send(new DeleteDocumentFolderCommand(id), cancellationToken);
        return response.ToResult(context);
    }
}
