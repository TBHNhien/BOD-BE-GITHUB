using Application.Common.Models;
using MediatR;

namespace Application.Handlers.AiChat.Commands.DeleteAiChatConversation;

public class DeleteAiChatConversationCommand : IRequest<AppResponse>
{
    public Guid Id { get; init; }
}
