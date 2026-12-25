using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Partners.Commands.DeletePartnerContact;

public class DeletePartnerContactCommandValidator : AbstractValidator<DeletePartnerContactCommand>
{
    public DeletePartnerContactCommandValidator()
    {
        RuleFor(x => x.PartnerId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.ContactId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);
    }
}
