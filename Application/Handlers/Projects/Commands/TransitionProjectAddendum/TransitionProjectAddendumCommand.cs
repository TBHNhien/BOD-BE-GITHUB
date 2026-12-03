using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.TransitionProjectAddendum;

public class TransitionProjectAddendumCommand : ProjectDocumentActionRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
