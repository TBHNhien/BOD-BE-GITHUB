using Domain.Entities.Business;
using Domain.Entities.System;

namespace Application.Handlers.Products.DTOs;

public record ProductDocumentFileResponse(
    ulong FileAttachmentId,
    string FileName,
    long Size,
    string? ContentType,
    string DownloadUrl);

public record ProductDocumentResponse(
    ulong Id,
    ulong ProductId,
    ProductDocumentType Type,
    string DisplayName,
    DateOnly? DocumentDate,
    string? Notes,
    ProductDocumentFileResponse File,
    bool AllowAiRead = true,
    DateTime? CreatedAt = null,
    DateTime? LastModifiedAt = null);

public record ProductDocumentUploadResponse(List<ProductDocumentFileResponse> Files);

public record ProductDocumentDownloadUrlResponse(
    string Mode,
    string? DownloadUrl,
    string FallbackFileUrl,
    string FileName,
    string ContentType,
    long Size);

public static class ProductDocumentMapper
{
    public static ProductDocumentFileResponse ToFileResponse(ulong productId, FileAttachment file) =>
        new(
            file.Id,
            file.FileName,
            file.Size,
            file.ContentType,
            $"/api/products/{productId}/document-files/{file.Id}/download");

    public static ProductDocumentResponse ToResponse(ProductDocument document) =>
        new(
            document.Id,
            document.ProductId,
            document.Type,
            document.DisplayName,
            document.DocumentDate,
            document.Notes,
            ToFileResponse(document.ProductId, document.File),
            document.AllowAiRead,
            document.CreatedAt,
            document.LastModifiedAt);
}
