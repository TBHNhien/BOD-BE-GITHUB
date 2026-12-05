using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerDetails;

public class GetPartnerDetailsQuery : IRequest<AppResponse<PartnerDetailResponse>>
{
    public ulong Id { get; set; }
}
