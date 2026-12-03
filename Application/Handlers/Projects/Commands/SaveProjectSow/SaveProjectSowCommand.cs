using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.SaveProjectSow;

public class SaveProjectSowCommand : ProjectSowWriteRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
