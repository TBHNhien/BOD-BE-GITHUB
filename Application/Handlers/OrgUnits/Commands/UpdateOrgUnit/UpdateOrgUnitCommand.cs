using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.UpdateOrgUnit;

public class UpdateOrgUnitCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    public string Name { get; set; } = string.Empty;
    public string? NameEn { get; set; }
    public ulong? ParentId { get; set; }
    public int Headcount { get; set; }
    public int DisplayOrder { get; set; }
    public bool IsActive { get; set; } = true;
}
