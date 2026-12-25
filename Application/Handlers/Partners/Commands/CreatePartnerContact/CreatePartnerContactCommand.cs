using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Commands.CreatePartnerContact;

public class CreatePartnerContactCommand : IRequest<AppResponse<PartnerContactResponse>>
{
    [JsonIgnore]
    public ulong PartnerId { get; set; }

    [JsonIgnore]
    public bool CustomerOnly { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? Title { get; set; }
    public string? Phone { get; set; }
    public string? Email { get; set; }
    public string? Notes { get; set; }
}
