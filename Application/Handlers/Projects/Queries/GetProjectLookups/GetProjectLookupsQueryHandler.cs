using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectLookups;

public class GetProjectLookupsQueryHandler(
    IUserRepository userRepository,
    IProjectRepository projectRepository,
    IProductRepository products,
    IResourceRoleRepository resourceRoles)
    : IRequestHandler<GetProjectLookupsQuery, AppResponse<ProjectLookupsResponse>>
{
    public async Task<AppResponse<ProjectLookupsResponse>> Handle(
        GetProjectLookupsQuery request, CancellationToken cancellationToken)
    {
        var managers = await userRepository.GetAllAsync(
            user => new ProjectManagerOption(user.Id,
                ((user.LastName ?? "") + " " + (user.FirstName ?? "")).Trim() != ""
                    ? ((user.LastName ?? "") + " " + (user.FirstName ?? "")).Trim()
                    : user.UserName ?? user.Email ?? ""),
            orderBy: users => users.OrderBy(u => u.LastName).ThenBy(u => u.FirstName).ThenBy(u => u.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var industries = await projectRepository.GetIndustryLookupsAsync(cancellationToken);
        var customers = await projectRepository.GetCustomerLookupsAsync(
            request.IsDigitalTransformation, request.ProvinceId, request.Status, request.ExcludeDraft,
            cancellationToken);
        var productOptions = await products.GetAllAsync(p => new ProjectProductOption(p.Id, p.Code, p.Name), asNoTracking: true, cancellationToken: cancellationToken);
        var roleOptions = await resourceRoles.GetAllAsync(
            selector: r => new ProjectResourceRoleOption(r.Id, r.Code, r.Name, r.DefaultUnitCost, r.Currency, r.SortOrder),
            predicate: r => r.IsActive,
            orderBy: q => q.OrderBy(r => r.SortOrder).ThenBy(r => r.Name).ThenBy(r => r.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);
        return AppResponse<ProjectLookupsResponse>.Success(new ProjectLookupsResponse(
            managers, industries, Enum.GetNames<ProjectStatus>(), Enum.GetNames<ScheduleStatus>(), customers,
            ProjectPhaseStatuses.Editable, Enum.GetNames<ProjectContractStatus>())
        {
            Products = productOptions.ToList(),
            ResourceRoles = roleOptions.ToList()
        });
    }
}
