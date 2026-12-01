using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.CreateCrmLead;

public class CreateCrmLeadCommandValidator : AbstractValidator<CreateCrmLeadCommand>
{
    public CreateCrmLeadCommandValidator()
    {
        RuleFor(x => x.CompanyName).NotEmpty().MaximumLength(200);
        RuleFor(x => x.ContactName).MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(254).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Source).IsInEnum();
        RuleFor(x => x.NeedDescription).NotEmpty().MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
