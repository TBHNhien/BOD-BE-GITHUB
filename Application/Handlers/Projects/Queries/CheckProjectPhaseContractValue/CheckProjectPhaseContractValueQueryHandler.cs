using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Repositories.Business;
using Domain.Exceptions;
using MediatR;
namespace Application.Handlers.Projects.Queries.CheckProjectPhaseContractValue;

public class CheckProjectPhaseContractValueQueryHandler(IProjectDossierRepository repository)
    : IRequestHandler<CheckProjectPhaseContractValueQuery, AppResponse<ProjectPhaseContractValueCheckResponse>>
{
    public async Task<AppResponse<ProjectPhaseContractValueCheckResponse>> Handle(CheckProjectPhaseContractValueQuery r, CancellationToken ct)
    {
        var p = await repository.LoadAsync(r.ProjectId, false, ct) ?? throw new ProjectDossierException(404, MessageConstants.Project.NotFound);
        if (r.PhaseId.HasValue && !p.Phases.Any(ph => ph.Id == r.PhaseId)) throw new ProjectDossierException(404, MessageConstants.Project.PhaseNotFound);
        return AppResponse<ProjectPhaseContractValueCheckResponse>.Success(ProjectPhaseContractValues.Check(p,
            phaseId: r.PhaseId, candidate: r.ContractValue, replace: r.ContractValueSpecified));
    }
}
