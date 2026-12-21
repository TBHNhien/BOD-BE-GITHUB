using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.AiChat.Commands.RenameAiChatConversation;

public class RenameAiChatConversationCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}
