using Application.Common.Extensions;
using Application.Common.Helpers;
using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrEmployees;

public class GetHrEmployeesQueryHandler(IHrEmployeeRepository hrEmployeeRepository)
    : IRequestHandler<GetHrEmployeesQuery, AppResponse<IPaginate<HrEmployeeResponse>>>
{
    public async Task<AppResponse<IPaginate<HrEmployeeResponse>>> Handle(
        GetHrEmployeesQuery request,
        CancellationToken cancellationToken)
    {
        var search = SearchNormalizer.BuildVietnameseTextSearchPredicate<HrEmployee>(
            request.Q,
            x => x.EmployeeCode,
            x => x.FullName,
            x => x.Email,
            x => x.JobTitle,
            x => x.DepartmentName);

        var headcountStatuses = HrEmployeeStatusExtensions.HeadcountStatuses;

        var result = await hrEmployeeRepository.GetPagingListAsync(
            selector: x => new HrEmployeeResponse
            {
                Id = x.Id,
                ExternalId = x.ExternalId,
                EmployeeCode = x.EmployeeCode,
                FullName = x.FullName,
                Email = x.Email,
                Phone = x.Phone,
                DepartmentId = x.DepartmentId,
                DepartmentExternalId = x.DepartmentExternalId,
                DepartmentCode = x.DepartmentCode,
                DepartmentName = x.DepartmentName,
                ManagerExternalEmployeeId = x.ManagerExternalEmployeeId,
                JobTitle = x.JobTitle,
                Status = x.Status.ToString(),
                JoinDate = x.JoinDate,
                ResignDate = x.ResignDate,
                SourceUpdatedAt = x.SourceUpdatedAt,
                LastSyncedAt = x.LastSyncedAt
            },
            predicate: search.AndAlso(x =>
                !x.IsDeletedAtSource &&
                (!request.DepartmentId.HasValue || x.DepartmentId == request.DepartmentId.Value) &&
                (!request.Status.HasValue || x.Status == request.Status.Value) &&
                (request.IncludeResigned || request.Status.HasValue || headcountStatuses.Contains(x.Status)) &&
                (!request.JoinDateFrom.HasValue || x.JoinDate >= request.JoinDateFrom.Value) &&
                (!request.JoinDateTo.HasValue || x.JoinDate <= request.JoinDateTo.Value)),
            orderBy: q => q.OrderBy(x => x.EmployeeCode).ThenBy(x => x.Id),
            page: request.Page,
            size: request.PageSize,
            cancellationToken: cancellationToken);

        return AppResponse<IPaginate<HrEmployeeResponse>>.Success(result);
    }
}
