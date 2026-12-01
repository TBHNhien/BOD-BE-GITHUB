using FluentValidation;

namespace Application.Handlers.CrmLeads.Commands.DeleteCrmLead;

public class DeleteCrmLeadCommandValidator : AbstractValidator<DeleteCrmLeadCommand>
{
    public DeleteCrmLeadCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
