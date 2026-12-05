using Application.Common.Models;
using Application.Handlers.Notifications.Commands;
using Application.Handlers.Notifications.Commands.DeleteAllNotificationById;
using Application.Handlers.Notifications.Commands.DeleteNotificationById;
using Application.Handlers.Notifications.Queries.GetNotifications;
using MediatR;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using WebApi.Extensions;

namespace WebApi.Endpoints;

public class NotificationEndpoint : IEndpoint
{
    public IServiceCollection AddServices(IServiceCollection service) => service;

    public IEndpointRouteBuilder MapEndpoints(IEndpointRouteBuilder endpoint)
    {
        var group = endpoint.MapGroup("/notifications")
            .RequireAuthorization()
            .WithTags("Notifications");

        group.MapGet("", GetMyNotificationsAsync)
            .WithName("GetMyNotifications")
            .WithSummary("Get my notifications")
            .WithDescription("Get notifications for the current user using cursor pagination and slice response.")
            .Produces<AppResponse<NotificationSliceResponse>>(StatusCodes.Status200OK);

        group.MapPatch("/{id}/read", MarkAsReadAsync)
            .WithName("MarkNotificationAsRead")
            .WithSummary("Mark notification as read")
            .WithDescription("Mark a single notification as read for the current user.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        group.MapPatch("/read-all", MarkAllAsReadAsync)
            .WithName("MarkAllNotificationsAsRead")
            .WithSummary("Mark all notifications as read")
            .WithDescription("Mark all notifications of the current user as read.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        group.MapDelete("/{id:long}", DeleteNotificationAsync)
            .WithName("DeleteNotification")
            .WithSummary("Delete notification")
            .WithDescription("Soft delete a single notification of the current user.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        group.MapDelete("/all", DeleteAllNotificationsAsync)
            .WithName("DeleteAllNotifications")
            .WithSummary("Delete all notifications")
            .WithDescription("Soft delete all notifications of the current user.")
            .Produces<AppResponse>(StatusCodes.Status200OK);

        return endpoint;
    }

    private static async Task<IResult> GetMyNotificationsAsync([AsParameters] GetNotificationsQuery request, IMediator mediator)
    {
        var response = await mediator.Send(request);
        return response.ToResult();
    }

    private static async Task<IResult> MarkAsReadAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new MarkAsReadCommand { Id = id });
        return response.ToResult();
    }

    private static async Task<IResult> MarkAllAsReadAsync(IMediator mediator)
    {
        var response = await mediator.Send(new MarkAllAsReadCommand());
        return response.ToResult();
    }

    private static async Task<IResult> DeleteNotificationAsync([FromRoute] ulong id, IMediator mediator)
    {
        var response = await mediator.Send(new DeleteNotificationByIdCommand
        {
            Id = id
        });
        return response.ToResult();
    }

    private static async Task<IResult> DeleteAllNotificationsAsync(IMediator mediator)
    {
        var response = await mediator.Send(new DeleteAllNotificationByIdCommand());
        return response.ToResult();
    }
}
