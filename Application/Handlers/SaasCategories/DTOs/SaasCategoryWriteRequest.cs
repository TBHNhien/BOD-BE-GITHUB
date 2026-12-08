using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.SaasCategories.DTOs;

public class SaasCategoryProductLinkRequest
{
    public ulong ProductId { get; set; }
    public decimal? RevenueSharePercent { get; set; }
}

public class SaasCategoryWriteRequest
{
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Description { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public decimal? Price { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public int SortOrder { get; set; }
    public bool IsActive { get; set; } = true;
    /// <summary>Products included in this package/combo with optional revenue allocation percentages. Null on PUT keeps existing links; empty array clears links.</summary>
    public SaasCategoryProductLinkRequest[]? Products { get; set; }
    /// <summary>Shorthand product IDs (revenueSharePercent defaults to null = even split).</summary>
    public ulong[]? ProductIds { get; set; }

    internal bool HasProductLinksUpdate => Products != null || ProductIds != null;

    internal SaasCategoryProductLinkRequest[] BuildMergedProductLinks()
    {
        var list = new List<SaasCategoryProductLinkRequest>();
        if (Products is { Length: > 0 })
            list.AddRange(Products);

        if (ProductIds is { Length: > 0 })
        {
            var existingIds = list.Select(x => x.ProductId).ToHashSet();
            foreach (var productId in ProductIds)
            {
                if (existingIds.Add(productId))
                {
                    list.Add(new SaasCategoryProductLinkRequest
                    {
                        ProductId = productId,
                        RevenueSharePercent = null
                    });
                }
            }
        }

        return list.ToArray();
    }

    internal void ApplyTo(SaasCategory category)
    {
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
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200)
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Name"));
        RuleFor(x => x.Description).MaximumLength(500)
            .Must(x => x?.Contains('\0') != true).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Description"));
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.SortOrder).GreaterThanOrEqualTo(0);

        RuleFor(x => x.ProductIds)
            .Must(ids => ids == null || ids.Distinct().Count() == ids.Length)
            .WithMessage(_ => MessageConstants.Validation.DuplicateProductLinks);
        RuleForEach(x => x.ProductIds).InclusiveBetween(1UL, (ulong)long.MaxValue);

        RuleFor(x => x.Products)
            .Must(items => items == null || items.All(i => i != null))
            .WithMessage("Product links cannot contain null entries.")
            .Must(items => items == null || items.Select(i => i.ProductId).Distinct().Count() == items.Length)
            .WithMessage(_ => MessageConstants.Validation.DuplicateProductLinks);

        RuleForEach(x => x.Products).ChildRules(item =>
        {
            item.RuleFor(p => p.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
            item.RuleFor(p => p.RevenueSharePercent)
                .GreaterThan(0m)
                .LessThanOrEqualTo(100m)
                .PrecisionScale(5, 2, true)
                .When(p => p.RevenueSharePercent.HasValue);
        });

        RuleFor(x => x)
            .Must(HasValidRevenueShareDistribution)
            .When(x => x.HasProductLinksUpdate)
            .WithMessage("When revenueSharePercent is specified, every product in the category must have a share and the total must equal 100.");
    }

    private static bool HasValidRevenueShareDistribution(SaasCategoryWriteRequest request)
    {
        var merged = request.BuildMergedProductLinks();
        if (merged.Length == 0)
            return true;

        var anySpecified = merged.Any(p => p.RevenueSharePercent.HasValue);
        if (!anySpecified)
            return true;

        return merged.All(p => p.RevenueSharePercent.HasValue) &&
               merged.Sum(p => p.RevenueSharePercent!.Value) == 100m;
    }
}
