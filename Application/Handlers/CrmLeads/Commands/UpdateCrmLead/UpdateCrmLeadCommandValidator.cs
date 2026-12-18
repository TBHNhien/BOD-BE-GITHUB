using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLead;

public class UpdateCrmLeadCommandValidator : AbstractValidator<UpdateCrmLeadCommand>
{
    public UpdateCrmLeadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
        RuleFor(x => x.PartnerId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Crm.CustomerInvalid)
            .When(x => x.PartnerId.HasValue);
        RuleFor(x => x.Name).MaximumLength(250);
        RuleFor(x => x.CompanyName).MaximumLength(200);
        RuleFor(x => x.ContactName).MaximumLength(200);
        RuleFor(x => x.Email).MaximumLength(254).EmailAddress().When(x => !string.IsNullOrEmpty(x.Email));
        RuleFor(x => x.Phone).MaximumLength(32);
        RuleFor(x => x.Source).IsInEnum();
        RuleFor(x => x.NeedDescription)
            .Must(CrmLeadNeedTypeExtensions.IsValidOrEmpty)
            .WithMessage(_ => MessageConstants.Crm.InvalidNeedDescription);
        RuleFor(x => x.Priority).IsInEnum();
        RuleForEach(x => x.IndustryIds)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.IndustryIds != null);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(4000);
    }
}
