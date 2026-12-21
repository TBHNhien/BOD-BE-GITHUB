using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatConversations;

public class GetAiChatConversationsQuery : IRequest<AppResponse<AiChatConversationListResponse>>
{
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}

public record AiChatConversationListResponse(List<AiChatConversationResponse> Items, bool HasNext);
