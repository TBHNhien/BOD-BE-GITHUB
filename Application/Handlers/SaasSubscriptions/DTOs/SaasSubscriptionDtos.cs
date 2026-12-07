using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using Mapster;

namespace Application.Handlers.SaasSubscriptions.DTOs;

public class SaasSubscriptionResponse
{
    public ulong Id { get; set; }
    public ulong? ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public string CustomerName { get; set; } = string.Empty;
    public ulong? SaasCategoryId { get; set; }
    public string? SaasCategoryCode { get; set; }
    public string? SaasCategoryName { get; set; }
    public decimal? SaasCategoryPrice { get; set; }
    public SaasBillingCycle? SaasCategoryBillingCycle { get; set; }
    public SaasPlanTier? PlanTier { get; set; }
    public decimal? ListPrice { get; set; }
    public decimal? Mrr { get; set; }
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

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config) =>
            config.NewConfig<SaasSubscription, SaasSubscriptionResponse>()
                .Map(x => x.SaasCategoryCode, x => x.SaasCategory != null ? x.SaasCategory.Code : null)
                .Map(x => x.SaasCategoryName, x => x.SaasCategory != null ? x.SaasCategory.Name : null)
                .Map(x => x.SaasCategoryPrice, x => x.SaasCategory != null ? x.SaasCategory.Price : null)
                .Map(x => x.SaasCategoryBillingCycle,
                    x => x.SaasCategory != null ? (SaasBillingCycle?)x.SaasCategory.BillingCycle : null);
    }
}

public class SaasSubscriptionWriteRequest
{
    public ulong? ProductId { get; set; }
    public string ProductName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string CustomerName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong? SaasCategoryId { get; set; }
    public SaasPlanTier? PlanTier { get; set; }
    public decimal? Mrr { get; set; }
    public DateOnly StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasSubscriptionStatus Status { get; set; } = SaasSubscriptionStatus.ACTIVE;
    public DateOnly? RenewedAt { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal void ApplyTo(SaasSubscription subscription)
    {
        subscription.ProductId = ProductId;
        subscription.ProductName = ProductName;
        subscription.CustomerName = CustomerName;
        subscription.SaasCategoryId = SaasCategoryId;
        subscription.PlanTier = PlanTier;
        subscription.Mrr = Mrr;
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
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductName).NotEmpty().MaximumLength(255)
            .Must(name => !name.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("ProductName"));
        RuleFor(x => x.CustomerName).NotEmpty().MaximumLength(255)
            .Must(name => !name.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("CustomerName"));
        RuleFor(x => x.SaasCategoryId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.PlanTier).IsInEnum();
        RuleFor(x => x.Mrr).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.StartDate).Must(date => date.Year is >= 2000 and <= 2100)
            .WithMessage("StartDate year must be between 2000 and 2100.");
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
