using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Commands.DeleteProductDocument;

public class DeleteProductDocumentCommandHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments)
    : IRequestHandler<DeleteProductDocumentCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteProductDocumentCommand request, CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse.Fail(MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var document = await productDocuments.FirstOrDefaultAsync(
            predicate: d => d.ProductId == request.ProductId && d.Id == request.DocumentId,
            asNoTracking: false,
            cancellationToken: cancellationToken);
        if (document == null)
            return AppResponse.Fail(MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        productDocuments.Remove(document);
        await productDocuments.SaveChangesAsync(cancellationToken);

        return AppResponse.Success(MessageConstants.MessageResponse.Success);
    }
}
