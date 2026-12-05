using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectPartners;

public class UpdateProjectPartnersCommand : IRequest<AppResponse>
{
    public long ExpectedProjectRevision { get; set; }
    [JsonIgnore]
    public ulong Id { get; set; }
    public ProjectPartnerLinkRequest[]? Items { get; set; }
}
