using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectProducts;

public class UpdateProjectProductsCommand : IRequest<AppResponse>
{
    public long ExpectedProjectRevision { get; set; }
    [JsonIgnore]
    public ulong Id { get; set; }
    public ProjectProductLinkRequest[]? Items { get; set; }
}
