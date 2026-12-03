using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.AcceptProjectPhase;

public class AcceptProjectPhaseCommand : ProjectPhaseAcceptanceRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
