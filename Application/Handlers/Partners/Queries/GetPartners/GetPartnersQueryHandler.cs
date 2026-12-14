using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartners;

public class GetPartnersQueryHandler(IPartnerRepository partnerRepository)
    : IRequestHandler<GetPartnersQuery, AppResponse<IPaginate<PartnerListItemResponse>>>
{
    public async Task<AppResponse<IPaginate<PartnerListItemResponse>>> Handle(
        GetPartnersQuery request, CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Partner>(request.Q, x => x.Code, x => x.Name);
        if (!string.IsNullOrWhiteSpace(request.Q))
        {
            var productSearch = SearchNormalizer.BuildVietnameseTextSearchPredicate<ProductPartner>(
                request.Q, link => link.Product.Code, link => link.Product.Name);
            var projectSearch = SearchNormalizer.BuildVietnameseTextSearchPredicate<ProjectPartner>(
                request.Q, link => link.Project.Code, link => link.Project.Name);
            search = ExpressionExtensions.OrElse(search, x =>
                x.ProductPartners.AsQueryable().Any(productSearch) ||
                x.ProjectPartners.AsQueryable().Any(projectSearch));
        }

        var partners = await partnerRepository.GetPagingListAsync<PartnerListItemResponse>(
            predicate: search.AndAlso(x =>
                (string.IsNullOrEmpty(request.PartnerType) || x.PartnerType == request.PartnerType) &&
                (string.IsNullOrEmpty(request.Status) || x.Status == request.Status) &&
                (request.ExcludeDraft != true || x.Status.ToUpper() != "DRAFT") &&
                (!request.IsCustomer.HasValue || x.IsCustomer == request.IsCustomer.Value) &&
                (!request.IsDigitalTransformation.HasValue || x.IsDigitalTransformation == request.IsDigitalTransformation.Value) &&
                (!request.ProvinceId.HasValue || x.ProvinceId == request.ProvinceId.Value) &&
                (!request.ProductId.HasValue || x.ProductPartners.Any(link => link.ProductId == request.ProductId.Value && link.Product.DeletedAt == null)) &&
                (!request.ProjectId.HasValue || x.ProjectPartners.Any(link => link.ProjectId == request.ProjectId.Value && link.Project.DeletedAt == null))),
            orderBy: query => OrderPartners(query, request.SortBy, request.SortDir),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        await partnerRepository.PopulateRelationshipSummariesAsync(partners.Items, cancellationToken);
        return AppResponse<IPaginate<PartnerListItemResponse>>.Success(partners);
    }

    private static IOrderedQueryable<Partner> OrderPartners(IQueryable<Partner> partners, string sortBy, string sortDir)
    {
        var ordered = (sortBy, sortDir) switch
        {
            ("name", "asc") => partners.OrderBy(x => x.Name),
            ("name", _) => partners.OrderByDescending(x => x.Name),
            ("code", "asc") => partners.OrderBy(x => x.Code),
            ("code", _) => partners.OrderByDescending(x => x.Code),
            ("createdat", "asc") => partners.OrderBy(x => x.CreatedAt == null).ThenBy(x => x.CreatedAt),
            ("createdat", _) => partners.OrderBy(x => x.CreatedAt == null).ThenByDescending(x => x.CreatedAt),
            (_, "asc") => partners.OrderBy(x => x.LastModifiedAt == null).ThenBy(x => x.LastModifiedAt),
            _ => partners.OrderBy(x => x.LastModifiedAt == null).ThenByDescending(x => x.LastModifiedAt)
        };

        return ordered.ThenBy(x => x.Id);
    }
}
