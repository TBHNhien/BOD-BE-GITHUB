using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLead;

public class UpdateCrmLeadCommandValidator : AbstractValidator<UpdateCrmLeadCommand>
{
    public UpdateCrmLeadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.PartnerId)
            .NotNull().WithMessage(_ => MessageConstants.Crm.CustomerRequired)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Crm.CustomerInvalid);
        RuleFor(x => x.CompanyName).MaximumLength(200);
        RuleFor(x => x.ContactName).MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(254).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
        RuleFor(x => x.Phone).MaximumLength(50);
        RuleFor(x => x.Source).IsInEnum();
        RuleFor(x => x.NeedDescription).MaximumLength(2000);
        RuleFor(x => x.Priority).IsInEnum();
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
