using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Notifications.Commands;

public class MarkAsReadCommand : IRequest<AppResponse>
{
    public ulong Id { get; set; }
}