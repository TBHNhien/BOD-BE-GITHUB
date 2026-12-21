using System.Net;
using Application.Common.Models;
using Application.Handlers.AiChat.DTOs;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatHistory;

public class GetAiChatHistoryQueryHandler(ICurrentUserService currentUser, IAiChatExchangeRepository repository)
    : IRequestHandler<GetAiChatHistoryQuery, AppResponse<AiChatHistoryResponse>>
{
    public async Task<AppResponse<AiChatHistoryResponse>> Handle(
        GetAiChatHistoryQuery request, CancellationToken cancellationToken)
    {
        if (currentUser.UserId is not > 0)
            return AppResponse<AiChatHistoryResponse>.Fail(statusCode: HttpStatusCode.Unauthorized);

        var rows = await repository.GetHistoryAsync(
            currentUser.UserId.Value, request.ConversationId, request.BeforeId, request.PageSize + 1, cancellationToken);
        var hasNext = rows.Count > request.PageSize;
        var items = rows.Take(request.PageSize)
            .Select(exchange => AiChatExchangeResponse.From(exchange, exchange.Conversation.PublicId))
            .ToList();

        return AppResponse<AiChatHistoryResponse>.Success(
            new AiChatHistoryResponse(items, hasNext, hasNext ? items[^1].Id : null));
    }
}
