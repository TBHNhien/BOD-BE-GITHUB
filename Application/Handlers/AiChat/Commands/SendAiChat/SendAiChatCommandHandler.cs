using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using MediatR;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommandHandler(
    ICurrentUserService currentUser,
    IAiChatClient aiChatClient,
    IAiChatExchangeRepository repository,
    IDateTimeService dateTimeService)
    : IRequestHandler<SendAiChatCommand, AppResponse<AiChatExchangeResponse>>
{
    public async Task<AppResponse<AiChatExchangeResponse>> Handle(
        SendAiChatCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse<AiChatExchangeResponse>.Fail(statusCode: HttpStatusCode.Unauthorized);

        var response = await aiChatClient.SendAsync(request.Message, request.Images, cancellationToken);
        if (response.Reply is not { } reply)
        {
            var message = response.StatusCode switch
            {
                HttpStatusCode.ServiceUnavailable => MessageConstants.AiChat.Unavailable,
                HttpStatusCode.GatewayTimeout => MessageConstants.AiChat.Timeout,
                HttpStatusCode.TooManyRequests => MessageConstants.AiChat.RateLimited,
                HttpStatusCode.BadRequest => MessageConstants.AiChat.ImageRequired,
                HttpStatusCode.RequestEntityTooLarge => MessageConstants.AiChat.ImageTooLarge,
                HttpStatusCode.UnsupportedMediaType => MessageConstants.AiChat.InvalidImage,
                _ => MessageConstants.AiChat.Failed
            };

            return AppResponse<AiChatExchangeResponse>.Fail(message, statusCode: response.StatusCode);
        }

        var exchange = new AiChatExchange
        {
            UserId = currentUser.UserId.Value,
            Question = request.Message,
            Answer = reply,
            CreatedAt = dateTimeService.UtcNow
        };

        repository.Add(exchange);
        await repository.SaveChangesAsync(cancellationToken);

        return AppResponse<AiChatExchangeResponse>.Success(
            new AiChatExchangeResponse(exchange.Id, exchange.Question, exchange.Answer, exchange.CreatedAt));
    }
}
