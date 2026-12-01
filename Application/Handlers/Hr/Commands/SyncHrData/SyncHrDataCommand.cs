using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using MediatR;

namespace Application.Handlers.Hr.Commands.SyncHrData;

public class SyncHrDataCommand : IRequest<AppResponse<HrSyncResultDto>>
{
    public bool ForceFullSync { get; set; }
    public string TriggerSource { get; set; } = "MANUAL";
}
