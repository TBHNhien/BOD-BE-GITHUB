using Application.Handlers.Partners.DTOs;
using FluentValidation;

namespace Application.Handlers.Partners.Commands.CreatePartner;

public class CreatePartnerCommandValidator : AbstractValidator<CreatePartnerCommand>
{
    public CreatePartnerCommandValidator()
    {
        Include(new PartnerWriteRequestValidator());
    }
}
