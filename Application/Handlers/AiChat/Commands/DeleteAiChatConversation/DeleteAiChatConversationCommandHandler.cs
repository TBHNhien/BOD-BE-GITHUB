using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Commands.DeleteAiChatConversation;

public class DeleteAiChatConversationCommandHandler(
    ICurrentUserService currentUser, IAiChatConversationRepository repository, IDateTimeService dateTimeService)
    : IRequestHandler<DeleteAiChatConversationCommand, AppResponse>
{
    public async Task<AppResponse> Handle(
        DeleteAiChatConversationCommand request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse.Fail(statusCode: HttpStatusCode.Unauthorized);

        return await repository.SoftDeleteAsync(
            currentUser.UserId.Value, request.Id, dateTimeService.UtcNow, cancellationToken)
            ? AppResponse.Success(MessageConstants.AiChat.ConversationDeleted)
            : AppResponse.Fail(MessageConstants.AiChat.ConversationNotFound, statusCode: HttpStatusCode.NotFound);
    }
}
