using System.Net;
using Application.Common.Constants;
using Application.Common.Localization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductDocument;

public class UpdateProductDocumentCommandHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments,
    IUnitOfWork uow)
    : IRequestHandler<UpdateProductDocumentCommand, AppResponse<ProductDocumentResponse>>
{
    public async Task<AppResponse<ProductDocumentResponse>> Handle(
        UpdateProductDocumentCommand request, CancellationToken cancellationToken)
    {
        return await uow.ExecuteInTransactionAsync(async ct =>
        {
            var product = await products.GetForUpdateAsync(request.ProductId, includeIndustries: false, ct);
            if (product == null)
                return AppResponse<ProductDocumentResponse>.Fail(
                    MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

            var document = await productDocuments.GetDocumentWithFileAsync(
                product.Id, request.DocumentId, asNoTracking: false, ct);
            if (document == null)
                return AppResponse<ProductDocumentResponse>.Fail(
                    MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

            var responseFile = document.File;

            if (request.Specifies(nameof(UpdateProductDocumentCommand.FileAttachmentId)) &&
                request.FileAttachmentId!.Value != document.FileAttachmentId)
            {
                var newFileId = request.FileAttachmentId.Value;
                var newFile = await productDocuments.GetProductFileAsync(product.Id, newFileId, ct);
                if (newFile == null)
                    return AppResponse<ProductDocumentResponse>.Fail(
                        L.Get("ProductDocument_UploadedFileNotFound"), statusCode: HttpStatusCode.BadRequest);

                if (await productDocuments.IsFileAttachedAsync(product.Id, newFileId, excludeDocumentId: document.Id, ct))
                    return AppResponse<ProductDocumentResponse>.Fail(
                        L.Get("ProductDocument_FileAlreadyAttached"), statusCode: HttpStatusCode.Conflict);

                document.FileAttachmentId = newFile.Id;
                document.File = null!;
                responseFile = newFile;
            }

            if (request.Specifies(nameof(UpdateProductDocumentCommand.Type)))
                document.Type = request.Type!.Value;

            if (request.Specifies(nameof(UpdateProductDocumentCommand.DisplayName)))
                document.DisplayName = request.DisplayName!.Trim();

            if (request.Specifies(nameof(UpdateProductDocumentCommand.DocumentDate)))
                document.DocumentDate = request.DocumentDate;

            if (request.Specifies(nameof(UpdateProductDocumentCommand.Notes)))
                document.Notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

            if (request.Specifies(nameof(UpdateProductDocumentCommand.AllowAiRead)))
                document.AllowAiRead = request.AllowAiRead!.Value;

            await productDocuments.SaveChangesAsync(ct);

            document.File = responseFile;
            return AppResponse<ProductDocumentResponse>.Success(ProductDocumentMapper.ToResponse(document));
        }, cancellationToken: cancellationToken);
    }
}
