using FluentValidation;

namespace Application.Handlers.Projects.Queries.GetProjectDashboard;

public class GetProjectDashboardQueryValidator : AbstractValidator<GetProjectDashboardQuery>
{
    private static readonly string[] AllowedFeaturedTabs =
    [
        "ALL",
        "IN_PROGRESS",
        "COMPLETED",
        "ACCEPTED",
        "DELAYED"
    ];

    public GetProjectDashboardQueryValidator()
    {
        RuleFor(x => x.Q).MaximumLength(2000);
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$").When(x => !string.IsNullOrEmpty(x.Currency));
        RuleFor(x => x.Year).InclusiveBetween(2000, 2100).When(x => x.Year.HasValue);
        RuleFor(x => x.Quarter).InclusiveBetween(1, 4).When(x => x.Quarter.HasValue);
        RuleFor(x => x.Month).InclusiveBetween(1, 12).When(x => x.Month.HasValue);
        RuleFor(x => x.ToDate).GreaterThanOrEqualTo(x => x.FromDate)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue);
        RuleFor(x => x.IndustryId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.IndustryId.HasValue);
        RuleFor(x => x.CustomerPartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.CustomerPartnerId.HasValue);
        RuleFor(x => x.SalesUserId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.SalesUserId.HasValue);
        RuleFor(x => x.ManagerUserId).InclusiveBetween(1UL, (ulong)long.MaxValue)
            .When(x => x.ManagerUserId.HasValue);
        RuleFor(x => x.FeaturedTab)
            .Must(tab => AllowedFeaturedTabs.Contains(tab))
            .WithMessage($"FeaturedTab must be one of: {string.Join(", ", AllowedFeaturedTabs)}.")
            .When(x => !string.IsNullOrWhiteSpace(x.FeaturedTab));
        RuleFor(x => x.FeaturedLimit).InclusiveBetween(1, 100);
    }
}
