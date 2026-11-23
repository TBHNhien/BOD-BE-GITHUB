using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Industries.DTOs;

public class IndustryWriteRequest
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(Industry industry)
    {
        industry.Name = Name;
        industry.Description = Description;
        industry.IsActive = IsActive;
    }
}

internal class IndustryWriteRequestValidator : AbstractValidator<IndustryWriteRequest>
{
    public IndustryWriteRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.Description).MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
