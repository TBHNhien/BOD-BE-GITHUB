using System.Text.Json.Serialization;
using Application.Common.Constants;
using Application.Handlers.Partners.DTOs;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using Mapster;

namespace Application.Handlers.SaasSubscriptions.DTOs;

public class SaasSubscriptionResponse
{
    public ulong Id { get; set; }
    public ulong? ProjectId { get; set; }
    public ulong? PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? RepresentativeName { get; set; }
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public ulong? ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public ulong? SaasCategoryId { get; set; }
    public string? SaasCategoryCode { get; set; }
    public string? SaasCategoryName { get; set; }
    public decimal? SaasCategoryPrice { get; set; }
    public SaasBillingCycle? SaasCategoryBillingCycle { get; set; }
    public SaasPlanTier? PlanTier { get; set; }
    public SaasBillingCycle? BillingCycle { get; set; }
    public decimal? ListPrice { get; set; }
    public decimal? Mrr { get; set; }
    /// <summary>One-off sales commission in VND, paid at the start date.</summary>
    public decimal? CommissionAmount { get; set; }
    /// <summary>True when a won opportunity is linked to the subscription; only then can a commission be entered.</summary>
    public bool IsClosedWon { get; set; }
    public int? AccountCount { get; set; }
    public string Currency => "VND";
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasSubscriptionStatus Status { get; set; }
    public DateOnly? RenewedAt { get; set; }
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasSubscriptionResponse FromEntity(
        SaasSubscription subscription,
        Partner? partner = null,
        Product? product = null,
        SaasCategory? category = null)
    {
        var resolvedPartner = partner ?? subscription.Partner;
        var resolvedProduct = product ?? subscription.Product;
        var resolvedCategory = category ?? subscription.SaasCategory;

        var response = subscription.Adapt<SaasSubscriptionResponse>();
        response.PartnerCode = resolvedPartner?.Code;
        response.PartnerName = resolvedPartner?.Name;
        response.RepresentativeName = resolvedPartner?.RepresentativeName;
        response.ProductCode = resolvedProduct?.Code;
        response.SaasCategoryCode = resolvedCategory?.Code;
        response.SaasCategoryName = resolvedCategory?.Name;
        response.SaasCategoryPrice = resolvedCategory?.Price;
        response.SaasCategoryBillingCycle = resolvedCategory?.BillingCycle;
        response.BillingCycle = subscription.BillingCycle ?? resolvedCategory?.BillingCycle;
        return response;
    }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<SaasSubscription, SaasSubscriptionResponse>()
                .Ignore(x => x.IsClosedWon)
                .Ignore(x => x.PartnerCode!)
                .Ignore(x => x.PartnerName!)
                .Ignore(x => x.RepresentativeName!)
                .Ignore(x => x.Contacts)
                .Ignore(x => x.ProductCode!)
                .Ignore(x => x.SaasCategoryCode!)
                .Ignore(x => x.SaasCategoryName!)
                .Ignore(x => x.SaasCategoryPrice!)
                .Ignore(x => x.SaasCategoryBillingCycle!);
    }
}

public class SaasSubscriptionWriteRequest
{
    public ulong? PartnerId { get; set; }
    public ulong? ProductId { get; set; }
    public string ProductName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string CustomerName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong? SaasCategoryId { get; set; }
    public SaasPlanTier? PlanTier { get; set; }
    public SaasBillingCycle? BillingCycle { get; set; }
    public decimal? Mrr { get; set; }
    /// <summary>One-off sales commission in VND, paid at the start date. Only accepted once the deal is won; omitted keeps the current value.</summary>
    public decimal? CommissionAmount
    {
        get;
        set
        {
            field = value;
            CommissionAmountSpecified = true;
        }
    }

    [JsonIgnore] public bool CommissionAmountSpecified { get; private set; }
    public int? AccountCount { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasSubscriptionStatus Status { get; set; } = SaasSubscriptionStatus.ACTIVE;
    public DateOnly? RenewedAt { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal void ApplyTo(SaasSubscription subscription)
    {
        subscription.PartnerId = PartnerId;
        subscription.ProductId = ProductId;
        subscription.ProductName = ProductName;
        subscription.CustomerName = CustomerName;
        subscription.SaasCategoryId = SaasCategoryId;
        subscription.PlanTier = PlanTier;
        subscription.BillingCycle = BillingCycle;
        subscription.Mrr = Mrr;
        if (CommissionAmountSpecified)
            subscription.CommissionAmount = CommissionAmount;
        subscription.AccountCount = AccountCount;
        subscription.StartDate = StartDate;
        subscription.EndDate = EndDate;
        subscription.Status = Status;
        subscription.RenewedAt = RenewedAt;
        subscription.Notes = Notes;
    }
}

internal class SaasSubscriptionWriteRequestValidator : AbstractValidator<SaasSubscriptionWriteRequest>
{
    public SaasSubscriptionWriteRequestValidator()
    {
        RuleFor(x => x.PartnerId)
            .NotNull().WithMessage("partnerId is required.")
            .InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductId)
            .NotNull().WithMessage("productId is required.")
            .InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.SaasCategoryId)
            .NotNull().WithMessage(_ => MessageConstants.SaasCategory.Required)
            .InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductName).MaximumLength(255)
            .Must(name => !name.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("ProductName"));
        RuleFor(x => x.CustomerName).MaximumLength(255)
            .Must(name => !name.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("CustomerName"));
        RuleFor(x => x.PlanTier).IsInEnum();
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.Mrr).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.CommissionAmount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.AccountCount).GreaterThanOrEqualTo(1)
            .WithMessage("AccountCount must be at least 1.")
            .When(x => x.AccountCount.HasValue);
        RuleFor(x => x.StartDate).Must(date => date.Year is >= 2000 and <= 2100)
            .WithMessage("StartDate year must be between 2000 and 2100.");
        RuleFor(x => x.EndDate)
            .NotNull().WithMessage("endDate is required when status is RENEWED.")
            .When(x => x.Status == SaasSubscriptionStatus.RENEWED);
        RuleFor(x => x.EndDate)
            .Must((request, end) => end == null || (end.Value >= request.StartDate && end.Value.Year <= 2100))
            .WithMessage("EndDate must be on or after StartDate.");
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.RenewedAt)
            .Must((request, renewed) => renewed == null || (renewed.Value >= request.StartDate && renewed.Value.Year <= 2100))
            .WithMessage("RenewedAt must be on or after StartDate.");
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}
