using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectLookups;

public class GetProjectLookupsQuery : IRequest<AppResponse<ProjectLookupsResponse>>
{
}

public record ProjectLookupsResponse(
    List<ProjectManagerOption> Managers,
    List<ProjectIndustryResponse> Industries,
    string[] ProjectStatuses,
    string[] ScheduleStatuses,
    List<ProjectCustomerResponse> Customers,
    string[] ProjectPhaseStatuses,
    string[] ProjectContractStatuses);

public record ProjectManagerOption(ulong Id, string Name);
