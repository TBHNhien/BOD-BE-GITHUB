using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectFinances;

public class GetProjectFinancesQuery : IRequest<AppResponse<IPaginate<ProjectFinanceResponse>>>
{
    public ulong Id { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}
