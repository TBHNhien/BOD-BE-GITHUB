using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Commands.RenameAiChatConversation;

public class RenameAiChatConversationCommandHandler(
    ICurrentUserService currentUser, IAiChatConversationRepository repository)
    : IRequestHandler<RenameAiChatConversationCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        RenameAiChatConversationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse.Fail(statusCode: HttpStatusCode.Unauthorized);

        return await repository.RenameAsync(currentUser.UserId.Value, request.Id, request.Title, cancellationToken)
            ? AppResponse.Success(MessageConstants.AiChat.ConversationRenamed)
            : AppResponse.Fail(MessageConstants.AiChat.ConversationNotFound, statusCode: HttpStatusCode.NotFound);
    }
}
