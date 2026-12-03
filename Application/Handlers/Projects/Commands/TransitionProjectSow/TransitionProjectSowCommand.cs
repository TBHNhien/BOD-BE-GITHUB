using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectSow;

public class TransitionProjectSowCommand : ProjectDocumentActionRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
