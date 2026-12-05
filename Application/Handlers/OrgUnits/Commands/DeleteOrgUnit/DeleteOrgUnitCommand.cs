using Application.Common.Models;
using MediatR;

namespace Application.Handlers.OrgUnits.Commands.DeleteOrgUnit;

public class DeleteOrgUnitCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
