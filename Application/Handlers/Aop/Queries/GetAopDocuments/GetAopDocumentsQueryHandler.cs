using Application.Common.Models;
using Application.Handlers.Aop.DTOs;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Aop.Queries.GetAopDocuments;

public sealed class GetAopDocumentsQueryHandler(IAopPlanRepository planRepository)
    : IRequestHandler<GetAopDocumentsQuery, AppResponse<List<AopDocumentDto>>>
{
    public async Task<AppResponse<List<AopDocumentDto>>> Handle(
        GetAopDocumentsQuery request, CancellationToken cancellationToken)
    {
        var docs = await planRepository.GetDocumentsAsync(
            AopConstants.DefaultCompanyCode, request.Year, request.Month, cancellationToken);

        return AppResponse<List<AopDocumentDto>>.Success(
            docs.Select(d => AopReportCalculator.ToDocumentDto(d, request.Year)).ToList());
    }
}
