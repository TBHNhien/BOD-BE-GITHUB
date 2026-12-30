using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocumentDownloadUrl;

public class GetProductDocumentDownloadUrlQueryHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    IProductDocumentStorageService productStorage)
    : IRequestHandler<GetProductDocumentDownloadUrlQuery, AppResponse<ProductDocumentDownloadUrlResponse>>
{
    public async Task<AppResponse<ProductDocumentDownloadUrlResponse>> Handle(
        GetProductDocumentDownloadUrlQuery request,
        CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
        {
            return AppResponse<ProductDocumentDownloadUrlResponse>.Fail(
                MessageConstants.Product.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        if (!await productDocuments.IsFileAttachedAsync(request.ProductId, request.FileId, cancellationToken: cancellationToken))
        {
            return AppResponse<ProductDocumentDownloadUrlResponse>.Fail(
                MessageConstants.Http.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var file = await productDocuments.GetProductFileAsync(request.ProductId, request.FileId, cancellationToken);
        if (file == null)
        {
            return AppResponse<ProductDocumentDownloadUrlResponse>.Fail(
                MessageConstants.Http.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        var contentType = string.IsNullOrWhiteSpace(file.ContentType) ? "application/octet-stream" : file.ContentType;
        var fallbackFileUrl = $"/api/products/{request.ProductId}/document-files/{file.Id}/download";

        var sasUrl = await productStorage.CreateReadDownloadSasUrlAsync(
            file.FilePath,
            file.FileName,
            contentType,
            asAttachment: !request.Inline,
            cancellationToken);

        if (!string.IsNullOrWhiteSpace(sasUrl))
        {
            return AppResponse<ProductDocumentDownloadUrlResponse>.Success(
                new ProductDocumentDownloadUrlResponse(
                    Mode: "DIRECT_URL",
                    DownloadUrl: sasUrl,
                    FallbackFileUrl: fallbackFileUrl,
                    FileName: file.FileName,
                    ContentType: contentType,
                    Size: file.Size));
        }

        return AppResponse<ProductDocumentDownloadUrlResponse>.Success(
            new ProductDocumentDownloadUrlResponse(
                Mode: "FILE_STREAM",
                DownloadUrl: null,
                FallbackFileUrl: fallbackFileUrl,
                FileName: file.FileName,
                ContentType: contentType,
                Size: file.Size));
    }
}
