using Application.Common.Models;
using Application.Handlers.Projects.Services;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectFinancialDetails;

public class GetProjectFinancialDetailsQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectFinancialDetailsQuery, AppResponse<object>>
{ public async Task<AppResponse<object>> Handle(GetProjectFinancialDetailsQuery r, CancellationToken ct) => AppResponse<object>.Success(await reader.FinancialDetailsAsync(r.ProjectId, r.AsOfDate, ct)); }
