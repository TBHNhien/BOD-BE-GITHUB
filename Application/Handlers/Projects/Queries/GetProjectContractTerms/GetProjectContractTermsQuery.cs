using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectContractTerms;

public class GetProjectContractTermsQuery : ProjectDossierListFilter, IRequest<AppResponse<object>>
{
    public ulong ProjectId { get; set; }
    public ulong? DocumentId { get; set; }
    public ulong? VersionId { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
