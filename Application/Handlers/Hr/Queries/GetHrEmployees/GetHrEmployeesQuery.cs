using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Paginate;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrEmployees;

public class GetHrEmployeesQuery : IRequest<AppResponse<IPaginate<HrEmployeeResponse>>>
{
    public string? Q { get; set; }
    public ulong? DepartmentId { get; set; }
    public HrEmployeeStatus? Status { get; set; }
    public bool IncludeResigned { get; set; } = true;
    public DateOnly? JoinDateFrom { get; set; }
    public DateOnly? JoinDateTo { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
