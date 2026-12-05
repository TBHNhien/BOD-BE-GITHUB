using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Notifications.Commands;

public class MarkAsReadCommandHandler(
    INotificationRepository repository,
    ICurrentUserService currentUserService
) : IRequestHandler<MarkAsReadCommand, AppResponse>
{
    public async Task<AppResponse> Handle(MarkAsReadCommand request, CancellationToken cancellationToken)
    {
        var notification = await repository.FirstOrDefaultAsync(
            predicate: x=> x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (notification == null)
        {
            return AppResponse.Fail(MessageConstants.Notification.NotFound);
        }

        if (notification.RecipientId != currentUserService.UserId)
        {
            return AppResponse.Fail(MessageConstants.Notification.NotYou);
        }

        notification.IsRead = true;

        repository.Update(notification);
        var result = await repository.SaveChangesAsync(cancellationToken);

        return result >= 0
            ? AppResponse.Success(MessageConstants.Notification.Success)
            : AppResponse.Fail(MessageConstants.Notification.Fail);
    }
}

