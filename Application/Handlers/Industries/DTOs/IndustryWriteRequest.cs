using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Industries.DTOs;

public class IndustryWriteRequest
{
    public string Code { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(Industry industry)
    {
        industry.Code = Code;
        industry.Name = Name;
        industry.Description = Description;
        industry.IsActive = IsActive;
    }
}

internal class IndustryWriteRequestValidator : AbstractValidator<IndustryWriteRequest>
{
    public IndustryWriteRequestValidator()
    {
        RuleFor(x => x.Code).NotEmpty().MaximumLength(100)
            .Must(HasNoNullCharacter).WithMessage("Code must not contain null characters.");
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(HasNoNullCharacter).WithMessage("Name must not contain null characters.");
        RuleFor(x => x.Description).MaximumLength(2000)
            .Must(HasNoNullCharacter).WithMessage("Description must not contain null characters.");
    }

    private static bool HasNoNullCharacter(string? value) => value?.Contains('\0') != true;
}
