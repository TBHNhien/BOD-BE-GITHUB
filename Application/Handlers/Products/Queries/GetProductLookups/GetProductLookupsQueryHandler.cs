using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using MediatR;

namespace Application.Handlers.Products.Queries.GetProductLookups;

public class GetProductLookupsQueryHandler(
    IUserRepository userRepository,
    IProductRepository productRepository
) : IRequestHandler<GetProductLookupsQuery, AppResponse<ProductLookupsResponse>>
{
    public async Task<AppResponse<ProductLookupsResponse>> Handle(
        GetProductLookupsQuery request,
        CancellationToken cancellationToken)
    {
        var owners = await userRepository.GetAllAsync(
            user => new ProductOwnerOption(
                user.Id,
                ((user.LastName ?? "") + " " + (user.FirstName ?? "")).Trim() != ""
                    ? ((user.LastName ?? "") + " " + (user.FirstName ?? "")).Trim()
                    : user.UserName ?? user.Email ?? ""),
            orderBy: users => users.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var industries = await productRepository.GetIndustryLookupsAsync(cancellationToken);
        var partners = await productRepository.GetPartnerLookupsAsync(cancellationToken);

        return AppResponse<ProductLookupsResponse>.Success(
            new ProductLookupsResponse(owners, industries, partners));
    }
}
