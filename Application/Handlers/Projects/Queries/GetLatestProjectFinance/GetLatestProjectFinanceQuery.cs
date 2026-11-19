using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetLatestProjectFinance;

public class GetLatestProjectFinanceQuery : IRequest<AppResponse<ProjectFinanceResponse?>>
{
    public ulong Id { get; set; }
}
