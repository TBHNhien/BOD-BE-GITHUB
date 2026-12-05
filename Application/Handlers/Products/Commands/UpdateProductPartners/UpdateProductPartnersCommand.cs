using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Products.DTOs;
using MediatR;

namespace Application.Handlers.Products.Commands.UpdateProductPartners;

public class UpdateProductPartnersCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public ProductPartnerLinkRequest[]? Items { get; set; }
}
