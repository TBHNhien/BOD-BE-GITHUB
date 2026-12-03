using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectAcceptance;

public class TransitionProjectAcceptanceCommand : ProjectDocumentActionRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
