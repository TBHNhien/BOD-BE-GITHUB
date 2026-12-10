using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.AiChat.Commands.SendAiChat;

public class SendAiChatCommandValidator : AbstractValidator<SendAiChatCommand>
{
    public SendAiChatCommandValidator()
    {
        RuleFor(x => x.Message)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .MaximumLength(8000)
            .Must(message => !message.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("message"));
    }
}
