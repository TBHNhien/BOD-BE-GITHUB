using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocumentDetails;

public class GetProductDocumentDetailsQueryHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments)
    : IRequestHandler<GetProductDocumentDetailsQuery, AppResponse<ProductDocumentResponse>>
{
    public async Task<AppResponse<ProductDocumentResponse>> Handle(
        GetProductDocumentDetailsQuery request, CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<ProductDocumentResponse>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var document = await productDocuments.GetDocumentWithFileAsync(
            request.ProductId, request.DocumentId, asNoTracking: true, cancellationToken);
        if (document == null)
            return AppResponse<ProductDocumentResponse>.Fail(
                MessageConstants.Http.NotFound, statusCode: HttpStatusCode.NotFound);

        return AppResponse<ProductDocumentResponse>.Success(ProductDocumentMapper.ToResponse(document));
    }
}
