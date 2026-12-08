using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomerCode;

public class UpdateCrmCustomerCodeCommandValidator : AbstractValidator<UpdateCrmCustomerCodeCommand>
{
    public UpdateCrmCustomerCodeCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(100)
            .Must(value => !value.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Code"));
    }
}
