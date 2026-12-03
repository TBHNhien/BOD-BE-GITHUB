using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectFinance;

[System.Text.Json.Serialization.JsonUnmappedMemberHandling(System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow)]
public class UpdateProjectFinanceCommand : ProjectFinanceUpdateRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
