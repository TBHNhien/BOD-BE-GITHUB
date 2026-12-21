using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.AiChat.Commands.RenameAiChatConversation;

public class RenameAiChatConversationCommandValidator : AbstractValidator<RenameAiChatConversationCommand>
{
    public RenameAiChatConversationCommandValidator()
    {
        RuleFor(x => x.Title)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(AiChatConversation.MaxTitleLength)
            .Must(title => !title.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("title"));
    }
}
