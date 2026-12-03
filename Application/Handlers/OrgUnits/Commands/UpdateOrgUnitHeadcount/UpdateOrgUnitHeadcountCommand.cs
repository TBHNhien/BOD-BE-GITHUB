using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitHeadcount;

public class UpdateOrgUnitHeadcountCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public int Headcount { get; set; }
}
