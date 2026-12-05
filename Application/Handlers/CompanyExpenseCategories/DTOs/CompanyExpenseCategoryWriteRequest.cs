using Application.Common.Constants;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.CompanyExpenseCategories.DTOs;

public class CompanyExpenseCategoryWriteRequest
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(CompanyExpenseCategory category)
    {
        category.Name = Name;
        category.SortOrder = SortOrder;
        category.IsActive = IsActive;
    }
}

internal class CompanyExpenseCategoryWriteRequestValidator : AbstractValidator<CompanyExpenseCategoryWriteRequest>
{
    public CompanyExpenseCategoryWriteRequestValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
