using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Projects.DTOs;
using MediatR;

namespace Application.Handlers.Projects.Commands.UpdateProjectProducts;

public class UpdateProjectProductsCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public ProjectProductLinkRequest[]? Items { get; set; }
}
