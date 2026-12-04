using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.SaveProjectFinancialDetails;

public class SaveProjectFinancialDetailsCommand : ProjectFinancialDetailsRequest, IRequest<AppResponse<ProjectDossierMutationResponse>>
{

}
