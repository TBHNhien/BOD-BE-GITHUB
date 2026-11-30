using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrDepartments;

public class GetHrDepartmentsQueryHandler(
    IHrDepartmentRepository hrDepartmentRepository,
    IHrEmployeeRepository hrEmployeeRepository
) : IRequestHandler<GetHrDepartmentsQuery, AppResponse<List<HrDepartmentResponse>>>
{
    public async Task<AppResponse<List<HrDepartmentResponse>>> Handle(
        GetHrDepartmentsQuery request,
        CancellationToken cancellationToken)
    {
        var departments = await hrDepartmentRepository.GetAllAsync(
            predicate: d => request.IncludeInactive || d.IsActive,
            orderBy: q => q.OrderBy(d => d.Name).ThenBy(d => d.Id),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var headcountStatuses = HrEmployeeStatusExtensions.HeadcountStatuses;
        var activeDeptIds = await hrEmployeeRepository.GetAllAsync(
            selector: e => e.DepartmentId,
            predicate: e => !e.IsDeletedAtSource && e.DepartmentId != null && headcountStatuses.Contains(e.Status),
            asNoTracking: true,
            cancellationToken: cancellationToken);

        var countByDepartmentId = activeDeptIds
            .Where(id => id.HasValue)
            .GroupBy(id => id!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var items = departments
            .Select(d => new HrDepartmentResponse
            {
                Id = d.Id,
                ExternalId = d.ExternalId,
                Code = d.Code,
                Name = d.Name,
                ParentExternalId = d.ParentExternalId,
                ManagerExternalEmployeeId = d.ManagerExternalEmployeeId,
                IsActive = d.IsActive,
                ActiveEmployeeCount = countByDepartmentId.GetValueOrDefault(d.Id, 0),
                SourceUpdatedAt = d.SourceUpdatedAt,
                LastSyncedAt = d.LastSyncedAt
            })
            .ToList();

        return AppResponse<List<HrDepartmentResponse>>.Success(items);
    }
}
