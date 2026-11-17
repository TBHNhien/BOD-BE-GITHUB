using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Notifications.Commands;

public class MarkAllAsReadCommand : IRequest<AppResponse>
{
}

public class MarkAllAsReadCommandHandler(
    INotificationRepository repository,
    ICurrentUserService currentUserService
) : IRequestHandler<MarkAllAsReadCommand, AppResponse>
{
    public async Task<AppResponse> Handle(MarkAllAsReadCommand request, CancellationToken ct)
    {
        if (!currentUserService.UserId.HasValue)
            return AppResponse.Fail(MessageConstants.Notification.UserNotFound);

        var updatedCount = await repository.MarkAllAsReadAsync(currentUserService.UserId.Value, ct);

        if (updatedCount > 0)
        {
            var message = string.Format(MessageConstants.Notification.MarkAllReadSuccess, updatedCount);
            return AppResponse.Success(message);
        }

        return AppResponse.Success(MessageConstants.Notification.AlreadyReadAll);
    }
}