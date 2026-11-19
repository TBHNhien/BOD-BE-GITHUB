using Application.Handlers.Partners.DTOs;
using FluentValidation;

namespace Application.Handlers.Partners.Commands.UpdatePartner;

public class UpdatePartnerCommandValidator : AbstractValidator<UpdatePartnerCommand>
{
    public UpdatePartnerCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        Include(new PartnerWriteRequestValidator());
    }
}
