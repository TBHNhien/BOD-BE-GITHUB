using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.AiChat.Queries.GetAiChatConversations;

public class GetAiChatConversationsQueryValidator : AbstractValidator<GetAiChatConversationsQuery>
{
    public GetAiChatConversationsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 100_000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
