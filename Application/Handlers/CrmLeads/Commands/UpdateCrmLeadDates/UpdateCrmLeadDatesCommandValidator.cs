using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLeadDates;

public class UpdateCrmLeadDatesCommandValidator : AbstractValidator<UpdateCrmLeadDatesCommand>
{
    public UpdateCrmLeadDatesCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0UL);

        RuleFor(x => x)
            .Must(x => x.CreatedAtSpecified || x.ConvertedAtSpecified)
            .WithMessage(_ => MessageConstants.Crm.LeadDatesRequired);

        RuleFor(x => x.CreatedAt)
            .NotNull()
            .WithMessage(_ => MessageConstants.Crm.LeadCreatedAtRequired)
            .When(x => x.CreatedAtSpecified);

        RuleFor(x => x.CreatedAt)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.CreatedAtSpecified && x.CreatedAt.HasValue);

        RuleFor(x => x.ConvertedAt)
            .Must(d => d!.Value.Year is >= 2000 and <= 2100)
            .WithMessage(_ => MessageConstants.Crm.DateOutOfRange)
            .When(x => x.ConvertedAtSpecified && x.ConvertedAt.HasValue);
    }
}
