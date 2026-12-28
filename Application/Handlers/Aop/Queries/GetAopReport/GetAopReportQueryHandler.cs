using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopReport;

public sealed class GetAopReportQueryHandler(IAopPlanRepository planRepository)
    : IRequestHandler<GetAopReportQuery, AppResponse<AopReportResponse>>
{
    public async Task<AppResponse<AopReportResponse>> Handle(
        GetAopReportQuery request, CancellationToken cancellationToken)
    {
        AopConstants.TryParsePeriod(request.Period, out var period);

        var plan = await planRepository.GetFullByCompanyAndYearAsync(
            AopConstants.DefaultCompanyCode, request.Year, cancellationToken);

        var categories = await planRepository.GetExpenseCategoriesAsync(
            includeInactiveAndDeleted: plan != null, cancellationToken);

        var report = AopReportCalculator.BuildReportResponse(
            plan, request.Year, period, request.Month, categories);

        return AppResponse<AopReportResponse>.Success(report);
    }
}
