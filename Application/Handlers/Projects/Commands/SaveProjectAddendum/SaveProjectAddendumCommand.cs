using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectAddendum;

public class SaveProjectAddendumCommand : ProjectAddendumWriteRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
