using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.PreviewProjectAddendum;

public class PreviewProjectAddendumQuery : ProjectDocumentActionRequest, IRequest<AppResponse<ProjectDossierPreviewResponse>> { }
