using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmCustomers.Commands.UpdateCrmCustomer;

public class UpdateCrmCustomerCommandValidator : AbstractValidator<UpdateCrmCustomerCommand>
{
    public UpdateCrmCustomerCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);

        RuleFor(x => x.Code)
            .NotEmpty()
            .MaximumLength(100)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Code"))
            .When(x => x.Code != null);

        RuleFor(x => x.Name)
            .NotEmpty()
            .MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));

        RuleFor(x => x.ProvinceId)
            .NotNull().WithMessage(_ => MessageConstants.Partner.DigitalTransformationProvinceRequired)
            .When(x => x.IsDigitalTransformation);

        RuleFor(x => x.ProvinceId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.ProvinceId.HasValue);

        RuleFor(x => x.PartnerType)
            .MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("PartnerType"))
            .When(x => x.PartnerType != null);

        RuleFor(x => x.TaxCode)
            .MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("TaxCode"))
            .When(x => x.TaxCode != null);

        RuleFor(x => x.RepresentativeName)
            .MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("RepresentativeName"))
            .When(x => x.RepresentativeName != null);

        RuleFor(x => x.Email)
            .MaximumLength(254)
            .EmailAddress().WithMessage(_ => MessageConstants.Credentials.EmailInvalid)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Email"))
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Phone)
            .MaximumLength(32)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Phone"))
            .When(x => x.Phone != null);

        RuleFor(x => x.Address)
            .MaximumLength(500)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Address"))
            .When(x => x.Address != null);

        RuleFor(x => x.Notes)
            .MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"))
            .When(x => x.Notes != null);

        RuleFor(x => x.Status)
            .NotEmpty()
            .MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Status"));

        RuleFor(x => x.IndustryId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.IndustryId.HasValue);

        RuleForEach(x => x.IndustryIds)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.IndustryIds != null);

        RuleFor(x => x.OwnerUserId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.OwnerUserId.HasValue);
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
