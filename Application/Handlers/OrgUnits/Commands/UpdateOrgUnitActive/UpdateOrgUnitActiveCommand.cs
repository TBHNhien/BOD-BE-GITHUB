using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnitActive;

public class UpdateOrgUnitActiveCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public bool IsActive { get; set; }
}
