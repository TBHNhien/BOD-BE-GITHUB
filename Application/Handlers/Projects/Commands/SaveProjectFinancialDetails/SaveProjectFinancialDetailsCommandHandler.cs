using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using MediatR;
namespace Application.Handlers.Projects.Commands.SaveProjectFinancialDetails;

public class SaveProjectFinancialDetailsCommandHandler(ProjectDossierService service) : IRequestHandler<SaveProjectFinancialDetailsCommand, AppResponse<ProjectDossierMutationResponse>>
{
    public async Task<AppResponse<ProjectDossierMutationResponse>> Handle(SaveProjectFinancialDetailsCommand r, CancellationToken ct) => AppResponse<ProjectDossierMutationResponse>.Success(await service.SaveFinancialDetailsAsync(r, ct));
}
