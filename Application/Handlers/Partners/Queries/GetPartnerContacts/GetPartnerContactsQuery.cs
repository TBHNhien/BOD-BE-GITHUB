using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Queries.GetPartnerContacts;

public class GetPartnerContactsQuery : IRequest<AppResponse<List<PartnerContactResponse>>>
{
    public ulong PartnerId { get; set; }

    [JsonIgnore]
    public bool CustomerOnly { get; set; }
}
