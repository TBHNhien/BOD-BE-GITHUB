using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.ConfirmProjectContract;

public class ConfirmProjectContractCommand : ProjectContractActionRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
