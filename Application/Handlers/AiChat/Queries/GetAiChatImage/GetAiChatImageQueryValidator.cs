using FluentValidation;

namespace Application.Handlers.AiChat.Queries.GetAiChatImage;

public class GetAiChatImageQueryValidator : AbstractValidator<GetAiChatImageQuery>
{
    public GetAiChatImageQueryValidator()
    {
        RuleFor(x => x.ExchangeId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ImageId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}
