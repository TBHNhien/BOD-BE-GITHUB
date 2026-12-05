using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectProgressReports;

public class GetProjectProgressReportsQuery : PaginationRequest, IRequest<AppResponse<IPaginate<ProjectProgressReportResponse>>>
{
    public ulong Id { get; init; }
}
