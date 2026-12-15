using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.SaasCategories.DTOs;

public class SaasCategoryWriteRequest
{
    public ulong ProductId { get; set; }
    public string? Code { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public decimal? Price { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;

    internal void ApplyTo(SaasCategory category)
    {
        category.ProductId = ProductId;
        if (Code != null)
            category.Code = Code;
        category.Name = Name;
        category.Description = Description;
        category.Price = Price;
        category.BillingCycle = BillingCycle;
        category.SortOrder = SortOrder;
        category.IsActive = IsActive;
    }
}

internal class SaasCategoryWriteRequestValidator : AbstractValidator<SaasCategoryWriteRequest>
{
    public SaasCategoryWriteRequestValidator()
    {
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Code).MaximumLength(100)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Code"))
            .When(x => x.Code != null);
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.Description).MaximumLength(500)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);
    }
}
