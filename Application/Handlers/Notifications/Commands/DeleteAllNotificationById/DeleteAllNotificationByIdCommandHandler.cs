using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System.Net;

namespace Application.Handlers.Notifications.Commands.DeleteAllNotificationById;

public class DeleteAllNotificationByIdCommand : IRequest<AppResponse>
{
}

public class DeleteAllNotificationByIdCommandHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeleteAllNotificationByIdCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteAllNotificationByIdCommand request, CancellationToken cancellationToken)
    {
        if (!currentUserService.UserId.HasValue)
        {
            return AppResponse.Fail(
                message: MessageConstants.Notification.UserNotFound,
                statusCode: HttpStatusCode.Unauthorized);
        }

        var allNotifications = await notificationRepository.GetAllAsync(
            predicate: x => x.RecipientId == currentUserService.UserId.Value,
            cancellationToken: cancellationToken);

        if (!allNotifications.Any())
        {
            return AppResponse.Success(
                message: MessageConstants.Notification.NothingToDelete,
                statusCode: HttpStatusCode.OK);
        }

        var deletedCount = allNotifications.Count;

        notificationRepository.RemoveRange(allNotifications);
        var result = await notificationRepository.SaveChangesAsync(cancellationToken);

        return result > 0
            ? AppResponse.Success(
                message: string.Format(MessageConstants.Notification.DeleteAllSuccess, deletedCount),
                statusCode: HttpStatusCode.OK)
            : AppResponse.Fail(
                message: MessageConstants.Notification.DeleteFail,
                statusCode: HttpStatusCode.BadRequest);
    }
}
