using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using MediatR;

namespace Application.Handlers.Hr.Queries.GetHrDepartments;

public class GetHrDepartmentsQuery : IRequest<AppResponse<List<HrDepartmentResponse>>>
{
    public bool IncludeInactive { get; set; }
}
