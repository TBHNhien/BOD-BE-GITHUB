using Application.Common.Models;
using Application.Handlers.Projects.Services;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectDocuments;

public class GetProjectDocumentsQueryHandler(ProjectDossierReader reader) : IRequestHandler<GetProjectDocumentsQuery, AppResponse<object>>
{ public async Task<AppResponse<object>> Handle(GetProjectDocumentsQuery r, CancellationToken ct) => AppResponse<object>.Success(await reader.DocumentsAsync(r.ProjectId, r.DocumentId, ct)); }
