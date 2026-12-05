using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectProgressReports;

public class GetProjectProgressReportsQueryHandler(IProjectRepository projectRepository)
    : IRequestHandler<GetProjectProgressReportsQuery, AppResponse<IPaginate<ProjectProgressReportResponse>>>
{
    public async Task<AppResponse<IPaginate<ProjectProgressReportResponse>>> Handle(
        GetProjectProgressReportsQuery request, CancellationToken cancellationToken)
    {
        if (!await projectRepository.AnyAsync(p => p.Id == request.Id, cancellationToken))
            return AppResponse<IPaginate<ProjectProgressReportResponse>>.Fail(
                MessageConstants.Project.NotFound, statusCode: HttpStatusCode.NotFound);

        var reports = await projectRepository.GetProgressReportsAsync(
            request.Id, request.Page, request.PageSize, cancellationToken);
        return AppResponse<IPaginate<ProjectProgressReportResponse>>.Success(reports);
    }
}
