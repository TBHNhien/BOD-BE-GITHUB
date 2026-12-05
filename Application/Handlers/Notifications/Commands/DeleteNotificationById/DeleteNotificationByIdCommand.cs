using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Notifications.Commands.DeleteNotificationById;

public class DeleteNotificationByIdCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}
