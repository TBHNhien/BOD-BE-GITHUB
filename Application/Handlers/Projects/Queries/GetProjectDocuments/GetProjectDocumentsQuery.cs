using Application.Common.Models;
using MediatR;
namespace Application.Handlers.Projects.Queries.GetProjectDocuments;

public class GetProjectDocumentsQuery : IRequest<AppResponse<object>> { public ulong ProjectId { get; set; } public ulong? DocumentId { get; set; } }
