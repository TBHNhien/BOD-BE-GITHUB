using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommand : IRequest<AppResponse<AiChatExchangeResponse>>
{
    public string Message { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    /// <summary>The conversation to continue, or an unused id to start one. Without it, the user's latest conversation.</summary>
    public Guid? ConversationId { get; init; }

    [JsonIgnore]
    public IReadOnlyList<AiChatImage> Images { get; init; } = [];
}
