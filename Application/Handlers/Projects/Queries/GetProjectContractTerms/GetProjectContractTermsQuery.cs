using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectContractTerms;

public class GetProjectContractTermsQuery : IRequest<AppResponse<object>>
{
    public ulong ProjectId { get; set; }
    public DateOnly? AsOfDate { get; set; }
}
