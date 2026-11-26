using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Products.DTOs;

public record ProductPartnerResponse(
    ulong PartnerId, string PartnerCode, string PartnerName, string RelationType, string? Notes);

public class ProductPartnerLinkRequest
{
    public ulong PartnerId { get; set; }
    public string RelationType
    {
        get;
        set => field = string.IsNullOrWhiteSpace(value) ? "PARTNER" : value.Trim();
    } = "PARTNER";
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class ProductPartnerLinksValidator : AbstractValidator<ProductPartnerLinkRequest[]>
{
    public ProductPartnerLinksValidator()
    {
        RuleFor(items => items)
            .Must(items => items.OfType<ProductPartnerLinkRequest>()
                .GroupBy(item => (item.PartnerId, item.RelationType))
                .All(group => group.Count() == 1))
            .WithMessage(_ => MessageConstants.Validation.DuplicatePartnerLinks);

        RuleForEach(items => items).NotNull().ChildRules(item =>
        {
            item.RuleFor(x => x.PartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue);
            item.RuleFor(x => x.RelationType).NotEmpty().MaximumLength(50)
                .Must(type => !type.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("RelationType"));
            item.RuleFor(x => x.Notes).MaximumLength(2000)
                .Must(notes => notes == null || !notes.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
        });
    }
}
