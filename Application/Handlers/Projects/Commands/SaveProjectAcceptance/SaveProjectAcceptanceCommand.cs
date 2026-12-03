using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectAcceptance;

public class SaveProjectAcceptanceCommand : ProjectAcceptanceWriteRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
