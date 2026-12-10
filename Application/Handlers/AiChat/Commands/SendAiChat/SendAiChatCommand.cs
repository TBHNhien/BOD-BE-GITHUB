using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using MediatR;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommand : IRequest<AppResponse<AiChatExchangeResponse>>
{
    public string Message { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
