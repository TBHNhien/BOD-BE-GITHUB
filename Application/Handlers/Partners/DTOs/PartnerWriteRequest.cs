using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Partners.DTOs;

public class PartnerWriteRequest
{
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string PartnerType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? ContactName { get; set => field = TrimOptional(value); }
    public string? Email { get; set => field = TrimOptional(value); }
    public string? Phone { get; set => field = TrimOptional(value); }
    public string? Address { get; set => field = TrimOptional(value); }
    public string? Notes { get; set => field = TrimOptional(value); }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;

    internal void ApplyTo(Partner partner)
    {
        partner.Code = Code;
        partner.Name = Name;
        partner.PartnerType = PartnerType;
        partner.ContactName = ContactName;
        partner.Email = Email;
        partner.Phone = Phone;
        partner.Address = Address;
        partner.Notes = Notes;
        partner.Status = Status;
    }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal class PartnerWriteRequestValidator : AbstractValidator<PartnerWriteRequest>
{
    public PartnerWriteRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100)
            .Must(HasNoNullCharacter).WithMessage("Code must not contain null characters.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage("Name must not contain null characters.");
        RuleFor(x => x.PartnerType).NotEmpty().MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage("PartnerType must not contain null characters.");
        RuleFor(x => x.ContactName).MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage("ContactName must not contain null characters.");
        RuleFor(x => x.Email).MaximumLength(254).EmailAddress()
            .Must(HasNoNullCharacter).WithMessage("Email must not contain null characters.");
        RuleFor(x => x.Phone).MaximumLength(32)
            .Must(HasNoNullCharacter).WithMessage("Phone must not contain null characters.");
        RuleFor(x => x.Address).MaximumLength(500)
            .Must(HasNoNullCharacter).WithMessage("Address must not contain null characters.");
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage("Notes must not contain null characters.");
        RuleFor(x => x.Status).NotEmpty().MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage("Status must not contain null characters.");
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
