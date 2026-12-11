using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommand : IRequest<AppResponse<AiChatExchangeResponse>>
{
    public string Message { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    [JsonIgnore]
    public IReadOnlyList<AiChatImage> Images { get; init; } = [];
}
