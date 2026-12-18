using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.FileAttachments.Queries;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Products.Queries.DownloadProductDocument;

public class DownloadProductDocumentQueryHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    IFileService storage)
    : IRequestHandler<DownloadProductDocumentQuery, AppResponse<DownloadFileResponse>>
{
    public async Task<AppResponse<DownloadFileResponse>> Handle(
        DownloadProductDocumentQuery request, CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<DownloadFileResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        if (!await productDocuments.IsFileAttachedAsync(request.ProductId, request.FileId, cancellationToken: cancellationToken))
            return AppResponse<DownloadFileResponse>.Fail(
                MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        var file = await productDocuments.GetProductFileAsync(request.ProductId, request.FileId, cancellationToken);
        if (file == null)
            return AppResponse<DownloadFileResponse>.Fail(
                MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        var stream = await storage.GetFileStreamAsync(file, cancellationToken);
        if (ReferenceEquals(stream, Stream.Null))
            return AppResponse<DownloadFileResponse>.Fail(
                MessageConstants.ProjectDossier.FileContentNotFound, statusCode: HttpStatusCode.NotFound);

        return AppResponse<DownloadFileResponse>.Success(new DownloadFileResponse
        {
            Stream = stream,
            FileName = file.FileName,
            ContentType = file.ContentType,
            Size = file.Size
        });
    }
}
