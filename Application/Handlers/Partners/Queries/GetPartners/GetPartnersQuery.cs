using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Application.Interfaces.Paginate;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartners;

public class GetPartnersQuery : PaginationRequest, IRequest<AppResponse<IPaginate<PartnerListItemResponse>>>
{
    public string? Q { get; set => field = value?.Trim(); }
    public string? PartnerType { get; set => field = value?.Trim(); }
    public string? Status { get; set => field = value?.Trim(); }
    public bool? ExcludeDraft { get; set; }
    public bool? IsCustomer { get; set; }
    public bool? IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }
    public ulong? ProductId { get; set; }
    public ulong? ProjectId { get; set; }
    public string SortBy { get; set => field = value.Trim().ToLowerInvariant(); } = "updatedat";
    public string SortDir { get; set => field = value.Trim().ToLowerInvariant(); } = "desc";
}
