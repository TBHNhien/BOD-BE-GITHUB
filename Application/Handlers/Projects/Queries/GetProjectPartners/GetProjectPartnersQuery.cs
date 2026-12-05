using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Queries.GetProjectPartners;

public class GetProjectPartnersQuery : IRequest<AppResponse<List<ProjectPartnerResponse>>>
{
    public ulong Id { get; set; }
}
