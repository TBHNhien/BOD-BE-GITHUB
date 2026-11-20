using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProducts;

public class GetProductsQueryHandler(IProductRepository productRepository)
    : IRequestHandler<GetProductsQuery, AppResponse<IPaginate<ProductResponse>>>
{
    public async Task<AppResponse<IPaginate<ProductResponse>>> Handle(
        GetProductsQuery request, CancellationToken cancellationToken)
    {
        var predicate = SearchNormalizer.BuildVietnameseTextSearchPredicate<Product>(
            request.Search, x => x.Code, x => x.Name, x => x.Description);

        var products = await productRepository.GetPagingListAsync<ProductResponse>(
            predicate: predicate.AndAlso(x =>
                (string.IsNullOrEmpty(request.Status) || x.Status == request.Status) &&
                (string.IsNullOrEmpty(request.PricingModel) || x.PricingModel == request.PricingModel) &&
                (!request.IndustryId.HasValue || x.ProductIndustries.Any(link => link.IndustryId == request.IndustryId.Value && link.Industry.DeletedAt == null)) &&
                (!request.OwnerUserId.HasValue || x.OwnerUserId == request.OwnerUserId.Value)),
            orderBy: x => x.OrderBy(x => x.Id),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        return AppResponse<IPaginate<ProductResponse>>.Success(products);
    }
}
