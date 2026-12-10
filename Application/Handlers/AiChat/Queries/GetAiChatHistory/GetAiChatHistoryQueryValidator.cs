using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.AiChat.Queries.GetAiChatHistory;

public class GetAiChatHistoryQueryValidator : AbstractValidator<GetAiChatHistoryQuery>
{
    public GetAiChatHistoryQueryValidator()
    {
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
        RuleFor(x => x.BeforeId)
            .InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.BeforeId.HasValue);
    }
}
