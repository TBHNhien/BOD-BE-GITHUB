using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopPlan;

public sealed class GetAopPlanQueryHandler(IAopPlanRepository planRepository)
    : IRequestHandler<GetAopPlanQuery, AppResponse<AopPlanResponse>>
{
    public async Task<AppResponse<AopPlanResponse>> Handle(
        GetAopPlanQuery request, CancellationToken cancellationToken)
    {
        var plan = await planRepository.GetFullByCompanyAndYearAsync(
            AopConstants.DefaultCompanyCode, request.Year, cancellationToken);

        var categories = await planRepository.GetExpenseCategoriesAsync(
            includeInactiveAndDeleted: plan != null, cancellationToken);

        var response = AopReportCalculator.BuildPlanResponse(plan, request.Year, categories);
        return AppResponse<AopPlanResponse>.Success(response);
    }
}
