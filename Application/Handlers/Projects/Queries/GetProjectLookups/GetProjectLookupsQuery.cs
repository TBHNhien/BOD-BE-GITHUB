using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectLookups;

public class GetProjectLookupsQuery : IRequest<AppResponse<ProjectLookupsResponse>>
{
    public bool? IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public string? Status { get; set; }
    public bool? ExcludeDraft { get; set; }
}

public record ProjectLookupsResponse(
    List<ProjectManagerOption> Managers,
    List<ProjectIndustryResponse> Industries,
    string[] ProjectStatuses,
    string[] ScheduleStatuses,
    List<ProjectCustomerResponse> Customers,
    string[] ProjectPhaseStatuses,
    string[] ProjectContractStatuses)
{
    public List<ProjectManagerOption> SalesAccounts => Managers;
    public List<ProjectProductOption> Products { get; init; } = [];
    public List<ProjectResourceRoleOption> ResourceRoles { get; init; } = [];
    public string[] DocumentTypes => Enum.GetNames<Domain.Entities.Business.ProjectDocumentType>();
    public string ProductRelationType => "IMPLEMENTATION";
}
public record ProjectProductOption(ulong Id, string Code, string Name);
public record ProjectResourceRoleOption(ulong Id, string Code, string Name, decimal DefaultUnitCost, string Currency, int SortOrder);

public record ProjectManagerOption(ulong Id, string Name);
