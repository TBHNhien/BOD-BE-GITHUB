using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopLookups;

public sealed class GetAopLookupsQueryHandler(IAopPlanRepository planRepository)
    : IRequestHandler<GetAopLookupsQuery, AppResponse<AopLookupsResponse>>
{
    public async Task<AppResponse<AopLookupsResponse>> Handle(
        GetAopLookupsQuery request, CancellationToken cancellationToken)
    {
        var categories = await planRepository.GetExpenseCategoriesAsync(
            includeInactiveAndDeleted: false, cancellationToken);

        var categoryDtos = categories
            .Select(c => new AopExpenseCategoryItemDto(c.Id, c.Code, c.Name, c.SortOrder, c.IsActive))
            .ToList();

        var revenueSources = AopConstants.RevenueSources
            .Select(s => new AopRevenueSourceItemDto(s.Code, s.Name, s.SortOrder))
            .ToList();

        return AppResponse<AopLookupsResponse>.Success(
            new AopLookupsResponse(categoryDtos, revenueSources));
    }
}
