using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLeadToCustomer;

public class ConvertCrmLeadToCustomerCommandValidator : AbstractValidator<ConvertCrmLeadToCustomerCommand>
{
    public ConvertCrmLeadToCustomerCommandValidator()
    {
        RuleFor(x => x.LeadId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.CustomerName)
            .MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("CustomerName"))
            .When(x => x.CustomerName != null);

        RuleFor(x => x.TaxCode)
            .MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("TaxCode"))
            .When(x => x.TaxCode != null);

        RuleFor(x => x.Address)
            .MaximumLength(500)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Address"))
            .When(x => x.Address != null);

        RuleFor(x => x.OpportunityName)
            .MaximumLength(250)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("OpportunityName"))
            .When(x => x.OpportunityName != null);

        RuleFor(x => x.OpportunityType)
            .IsInEnum().WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.FinalValue)
            .GreaterThanOrEqualTo(0m).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.PartnerId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.PartnerId.HasValue);

        RuleFor(x => x.ProjectId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.ProjectId.HasValue);

        RuleFor(x => x.OwnerUserId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.OwnerUserId.HasValue);

        RuleFor(x => x.Notes)
            .MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"))
            .When(x => x.Notes != null);
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
