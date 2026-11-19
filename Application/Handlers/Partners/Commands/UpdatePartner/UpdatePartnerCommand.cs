using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using MediatR;

namespace Application.Handlers.Partners.Commands.UpdatePartner;

public class UpdatePartnerCommand : PartnerWriteRequest, IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
