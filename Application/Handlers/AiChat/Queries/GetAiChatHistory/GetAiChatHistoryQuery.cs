using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatHistory;

public class GetAiChatHistoryQuery : IRequest<AppResponse<AiChatHistoryResponse>>
{
    public Guid? ConversationId { get; set; }
    public ulong? BeforeId { get; set; }
    public int PageSize { get; set; } = AppConstants.DefaultPageSize;
}

public record AiChatHistoryResponse(List<AiChatExchangeResponse> Items, bool HasNext, ulong? NextBeforeId);
