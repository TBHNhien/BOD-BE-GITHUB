using System.Net;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatConversations;

public class GetAiChatConversationsQueryHandler(
    ICurrentUserService currentUser, IAiChatConversationRepository repository)
    : IRequestHandler<GetAiChatConversationsQuery, AppResponse<AiChatConversationListResponse>>
{
    public async Task<AppResponse<AiChatConversationListResponse>> Handle(
        GetAiChatConversationsQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse<AiChatConversationListResponse>.Fail(statusCode: HttpStatusCode.Unauthorized);

        var rows = await repository.GetPageAsync(
            currentUser.UserId.Value, (request.Page - 1) * request.PageSize, request.PageSize + 1, cancellationToken);

        return AppResponse<AiChatConversationListResponse>.Success(new AiChatConversationListResponse(
            rows.Take(request.PageSize).Select(AiChatConversationResponse.From).ToList(),
            rows.Count > request.PageSize));
    }
}
