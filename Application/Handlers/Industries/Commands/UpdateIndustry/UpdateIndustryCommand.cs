using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Industries.DTOs;
using MediatR;

namespace Application.Handlers.Industries.Commands.UpdateIndustry;

public class UpdateIndustryCommand : IndustryWriteRequest, IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
}
