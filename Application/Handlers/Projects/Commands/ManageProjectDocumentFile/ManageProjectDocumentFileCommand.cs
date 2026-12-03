using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.ManageProjectDocumentFile;

public class ManageProjectDocumentFileCommand : ProjectDocumentFileRequest, IRequest<AppResponse<ProjectDossierMutationResponse>> { }
