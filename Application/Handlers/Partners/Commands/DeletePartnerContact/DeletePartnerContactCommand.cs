using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Partners.Commands.DeletePartnerContact;

public class DeletePartnerContactCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong PartnerId { get; set; }

    [JsonIgnore]
    public ulong ContactId { get; set; }

    [JsonIgnore]
    public bool CustomerOnly { get; set; }
}
