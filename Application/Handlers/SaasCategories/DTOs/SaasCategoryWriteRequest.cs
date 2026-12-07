using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.SaasCategories.DTOs;

public class SaasCategoryWriteRequest
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(SaasCategory category)
    {
        category.Name = Name;
        category.Description = Description;
        category.SortOrder = SortOrder;
        category.IsActive = IsActive;
    }
}

internal class SaasCategoryWriteRequestValidator : AbstractValidator<SaasCategoryWriteRequest>
{
    public SaasCategoryWriteRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.Description).MaximumLength(500)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
