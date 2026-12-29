using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.CreateProductDocument;

public class CreateProductDocumentCommandHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    IUnitOfWork uow)
    : IRequestHandler<CreateProductDocumentCommand, AppResponse<ProductDocumentResponse>>
{
    public async Task<AppResponse<ProductDocumentResponse>> Handle(
        CreateProductDocumentCommand request, CancellationToken cancellationToken)
    {
        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            var product = await products.GetForUpdateAsync(request.ProductId, includeIndustries: false, ct);
            if (product == null)
                return AppResponse<ProductDocumentResponse>.Fail(
                    MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

            var file = await productDocuments.GetProductFileAsync(product.Id, request.FileAttachmentId, ct);
            if (file == null)
                return AppResponse<ProductDocumentResponse>.Fail(
                    L.Get("ProductDocument_UploadedFileNotFound"), statusCode: HttpStatusCode.BadRequest);

            if (await productDocuments.IsFileAttachedAsync(product.Id, request.FileAttachmentId, cancellationToken: ct))
                return AppResponse<ProductDocumentResponse>.Fail(
                    L.Get("ProductDocument_FileAlreadyAttached"), statusCode: HttpStatusCode.Conflict);

            var document = new ProductDocument
            {
                ProductId = product.Id,
                FileAttachmentId = file.Id,
                Type = request.Type,
                DisplayName = request.DisplayName.Trim(),
                DocumentDate = request.DocumentDate,
                Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim(),
                AllowAiRead = request.AllowAiRead
            };

            productDocuments.Add(document);
            await productDocuments.SaveChangesAsync(ct);

            document.File = file;
            return AppResponse<ProductDocumentResponse>.Success(
                ProductDocumentMapper.ToResponse(document),
                statusCode: HttpStatusCode.Created);
        }, cancellationToken: cancellationToken);
    }
}
