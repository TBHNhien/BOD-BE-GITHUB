using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustryList;

public class GetIndustryListQuery : PaginationRequest, IRequest<AppResponse<IPaginate<IndustryResponse>>>
{
    public string? Q { get; set => field = value?.Trim(); }
    public bool? IsActive { get; set; }
}
