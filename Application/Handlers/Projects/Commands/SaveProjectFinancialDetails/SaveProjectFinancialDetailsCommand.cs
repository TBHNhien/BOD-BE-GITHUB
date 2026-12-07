using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;
namespace Application.Handlers.Projects.Commands.SaveProjectFinancialDetails;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class SaveProjectFinancialDetailsCommand : ProjectFinancialDetailsRequest, IRequest<AppResponse<ProjectDossierMutationResponse>>
{

}
