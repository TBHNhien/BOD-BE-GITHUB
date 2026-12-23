using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.DigitalTransformationRevenues.Common;
using Application.Handlers.DigitalTransformationRevenues.DTOs;
using Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueSummary;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenues;

public class GetDigitalTransformationRevenuesQueryHandler(
    IProjectRepository projectRepository,
    IDateTimeService dateTimeService,
    ProjectSuggestedCostService suggestedCosts)
    : IRequestHandler<GetDigitalTransformationRevenuesQuery, AppResponse<List<DigitalTransformationProjectItemDto>>>
{
    public async Task<AppResponse<List<DigitalTransformationProjectItemDto>>> Handle(
        GetDigitalTransformationRevenuesQuery request,
        CancellationToken cancellationToken)
    {
        var (resolvedFrom, resolvedTo) = PeriodFilterHelper.Resolve(
            request.From,
            request.To,
            request.Year,
            request.Quarter);

        var today = DateOnly.FromDateTime(dateTimeService.SeaNow);
        var cutoff = request.AsOfDate ?? resolvedTo ?? today;
        if (cutoff > today) cutoff = today;

        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<Project>(
            request.Q,
            x => x.Code,
            x => x.Name,
            x => x.CustomerPartner!.Name,
            x => x.CustomerPartner!.Province!.Code,
            x => x.CustomerPartner!.Province!.Name);

        var periodPredicate = ProjectReportingScope.InPeriod(resolvedFrom, resolvedTo);
        var projects = await projectRepository.GetDashboardProjectsAsync(
            search
                .AndAlso(periodPredicate)
                .AndAlso(ProjectReportingScope.DashboardSegment(true))
                .AndAlso(p =>
                    (!request.ProvinceId.HasValue || p.CustomerPartner!.ProvinceId == request.ProvinceId.Value) &&
                    (request.Currency == null || p.Currency == request.Currency)),
            cancellationToken);

        var suggestedContext = await suggestedCosts.LoadContextAsync(cutoff, cancellationToken);
        var items = projects
            .Where(p => p.CustomerPartner?.Province != null)
            .Select(p => GetDigitalTransformationRevenueSummaryQueryHandler.MapProjectItem(p, cutoff, resolvedFrom, suggestedCost: suggestedContext.ResolveForProject(p, cutoff)))
            .OrderByDescending(x => x.Revenue)
            .ThenByDescending(x => x.ContractValue)
            .ThenBy(x => x.ProvinceName)
            .ThenBy(x => x.Id)
            .ToList();

        return AppResponse<List<DigitalTransformationProjectItemDto>>.Success(items);
    }
}
