using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectAllocations;

public class UpdateProjectAllocationsCommand : ProjectAllocationsRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
