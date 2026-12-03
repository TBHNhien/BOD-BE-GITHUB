using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.PreviewProjectAcceptance;

public class PreviewProjectAcceptanceQuery : ProjectDocumentActionRequest, IRequest<AppResponse<ProjectDossierPreviewResponse>> { }
