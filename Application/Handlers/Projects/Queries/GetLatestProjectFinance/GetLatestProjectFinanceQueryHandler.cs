using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetLatestProjectFinance;

public class GetLatestProjectFinanceQueryHandler(
    IProjectRepository projectRepository,
    IDateTimeService clock,
    ProjectSuggestedCostService suggestedCosts)
    : IRequestHandler<GetLatestProjectFinanceQuery, AppResponse<ProjectFinanceResponse?>>
{
    public async Task<AppResponse<ProjectFinanceResponse?>> Handle(
        GetLatestProjectFinanceQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<ProjectFinanceResponse?>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var today = DateOnly.FromDateTime(clock.SeaNow);
        var cutoff = request.AsOfDate is { } asOf && asOf < today ? asOf : today;
        var suggestedContext = await suggestedCosts.LoadContextAsync(cutoff, cancellationToken);
        var snapshot = await projectRepository.GetLatestProjectFinanceAsync(
            request.Id, cancellationToken, request.AsOfDate, suggestedContext);
        return AppResponse<ProjectFinanceResponse?>.Success(snapshot);
    }
}
