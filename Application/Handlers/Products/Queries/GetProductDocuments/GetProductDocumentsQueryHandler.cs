using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductDocuments;

public class GetProductDocumentsQueryHandler(
    IProductRepository products,
    IProductDocumentRepository productDocuments)
    : IRequestHandler<GetProductDocumentsQuery, AppResponse<List<ProductDocumentResponse>>>
{
    public async Task<AppResponse<List<ProductDocumentResponse>>> Handle(
        GetProductDocumentsQuery request, CancellationToken cancellationToken)
    {
        if (!await products.AnyAsync(p => p.Id == request.ProductId, cancellationToken))
            return AppResponse<List<ProductDocumentResponse>>.Fail(
                MessageConstants.Product.NotFound, statusCode: HttpStatusCode.NotFound);

        var items = await productDocuments.GetDocumentsWithFileAsync(request.ProductId, request.Type, cancellationToken);
        return AppResponse<List<ProductDocumentResponse>>.Success(
            items.Select(ProductDocumentMapper.ToResponse).ToList());
    }
}
