using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using MediatR;

namespace Application.Handlers.Industries.Queries.GetIndustryDetails;

public class GetIndustryDetailsQuery : IRequest<AppResponse<IndustryResponse>>
{
    public ulong Id { get; set; }
}
