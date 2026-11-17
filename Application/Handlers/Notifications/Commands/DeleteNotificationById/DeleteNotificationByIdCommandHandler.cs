using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;
using System.Net;

namespace Application.Handlers.Notifications.Commands.DeleteNotificationById;

public class DeleteNotificationByIdCommandHandler(
    INotificationRepository notificationRepository,
    ICurrentUserService currentUserService)
    : IRequestHandler<DeleteNotificationByIdCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteNotificationByIdCommand request, CancellationToken cancellationToken)
    {
        var notification = await notificationRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id,
            cancellationToken: cancellationToken);

        if (notification == null)
        {
            return AppResponse.Fail(
                message: MessageConstants.Notification.NotFound,
                statusCode: HttpStatusCode.NotFound);
        }

        if (notification.RecipientId != currentUserService.UserId)
        {
            return AppResponse.Fail(
                message: MessageConstants.Notification.NotYou,
                statusCode: HttpStatusCode.Forbidden);
        }

        notificationRepository.Remove(notification);

        var result = await notificationRepository.SaveChangesAsync(cancellationToken);

        return result > 0
            ? AppResponse.Success(
                message: MessageConstants.Notification.DeleteSuccess,
                statusCode: HttpStatusCode.OK)
            : AppResponse.Fail(
                message: MessageConstants.Notification.DeleteFail,
                statusCode: HttpStatusCode.BadRequest);
    }
}
