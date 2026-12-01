using System.Net;
using Application.Common.Models;
using Application.Handlers.Hr.DTOs;
using Application.Interfaces.Services;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.Hr.Commands.SyncHrData;

public class SyncHrDataCommandHandler(
    IHrSyncService hrSyncService,
    ICurrentUserService currentUserService
) : IRequestHandler<SyncHrDataCommand, AppResponse<HrSyncResultDto>>
{
    public async Task<AppResponse<HrSyncResultDto>> Handle(
        SyncHrDataCommand request,
        CancellationToken cancellationToken)
    {
        var triggeredByUserId = string.Equals(request.TriggerSource, "MANUAL", StringComparison.OrdinalIgnoreCase)
            ? currentUserService.UserId
            : null;

        var result = await hrSyncService.SyncAsync(
            request.ForceFullSync,
            request.TriggerSource,
            triggeredByUserId,
            cancellationToken);

        if (string.Equals(result.Status, nameof(HrSyncStatus.RUNNING), StringComparison.OrdinalIgnoreCase))
            return AppResponse<HrSyncResultDto>.Fail(result.ErrorMessage, data: result, statusCode: HttpStatusCode.Conflict);

        if (string.Equals(result.Status, nameof(HrSyncStatus.FAILED), StringComparison.OrdinalIgnoreCase))
            return AppResponse<HrSyncResultDto>.Fail(result.ErrorMessage, data: result, statusCode: HttpStatusCode.BadGateway);

        return AppResponse<HrSyncResultDto>.Success(result);
    }
}
