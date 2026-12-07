using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Partners.DTOs;

public class PartnerWriteRequest
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string PartnerType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? ContactName { get; set => field = TrimOptional(value); }
    public string? Email { get; set => field = TrimOptional(value); }
    public string? Phone { get; set => field = TrimOptional(value); }
    public string? Address { get; set => field = TrimOptional(value); }
    public string? Notes { get; set => field = TrimOptional(value); }
    public string Status { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public bool IsDigitalTransformation { get; set; }
    public ulong? ProvinceId { get; set; }

    internal void ApplyTo(Partner partner, string? resolvedName = null)
    {
        partner.Name = resolvedName ?? Name;
        partner.PartnerType = PartnerType;
        partner.ContactName = ContactName;
        partner.Email = Email;
        partner.Phone = Phone;
        partner.Address = Address;
        partner.Notes = Notes;
        partner.Status = Status;
        partner.IsDigitalTransformation = IsDigitalTransformation;
        partner.ProvinceId = ProvinceId;
    }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}

internal class PartnerWriteRequestValidator : AbstractValidator<PartnerWriteRequest>
{
    public PartnerWriteRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"))
            .When(x => !x.IsDigitalTransformation);
        RuleFor(x => x.ProvinceId)
            .NotNull().WithMessage(_ => MessageConstants.Partner.DigitalTransformationProvinceRequired)
            .When(x => x.IsDigitalTransformation);
        RuleFor(x => x.ProvinceId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue)
            .When(x => x.ProvinceId.HasValue);
        RuleFor(x => x.PartnerType).NotEmpty().MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("PartnerType"));
        RuleFor(x => x.ContactName).MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("ContactName"));
        RuleFor(x => x.Email).MaximumLength(254).EmailAddress()
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Email"));
        RuleFor(x => x.Phone).MaximumLength(32)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Phone"));
        RuleFor(x => x.Address).MaximumLength(500)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Address"));
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
        RuleFor(x => x.Status).NotEmpty().MaximumLength(50)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Status"));
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
