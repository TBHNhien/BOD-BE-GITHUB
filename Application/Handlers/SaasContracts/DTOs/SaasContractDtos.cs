using System.Text.Json.Serialization;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Partners.DTOs;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Handlers.SaasContracts.DTOs;

public class SaasReceiptResponse
{
    public ulong Id { get; set; }
    public ulong PaymentScheduleId { get; set; }
    public DateOnly ReceivedDate { get; set; }
    public decimal Amount { get; set; }
    public string? Reference { get; set; }
    public string? Notes { get; set; }
    public bool IsVoided { get; set; }
    public DateTime? VoidedAt { get; set; }
    public ulong? VoidedByUserId { get; set; }
    public string? VoidReason { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasReceiptResponse FromEntity(SaasReceipt r) => new()
    {
        Id = r.Id,
        PaymentScheduleId = r.PaymentScheduleId,
        ReceivedDate = r.ReceivedDate,
        Amount = r.Amount,
        Reference = r.Reference,
        Notes = r.Notes,
        IsVoided = r.IsVoided,
        VoidedAt = r.VoidedAt,
        VoidedByUserId = r.VoidedByUserId,
        VoidReason = r.VoidReason,
        CreatorId = r.CreatorId,
        CreatedAt = r.CreatedAt,
        LastModifierId = r.LastModifierId,
        LastModifiedAt = r.LastModifiedAt
    };
}

public class SaasPaymentScheduleResponse
{
    public ulong Id { get; set; }
    public ulong ContractId { get; set; }
    public string Title { get; set; } = string.Empty;
    public DateOnly? ServiceFrom { get; set; }
    public DateOnly? ServiceTo { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal RemainingAmount { get; set; }
    public string Status { get; set; } = nameof(SaasPaymentScheduleStatus.UNPAID);
    public bool IsOverdue { get; set; }
    public string? Notes { get; set; }
    public List<SaasReceiptResponse> Receipts { get; set; } = [];
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasPaymentScheduleResponse FromEntity(SaasPaymentSchedule s, DateOnly today, bool includeReceipts = true)
    {
        var validReceipts = s.Receipts.Where(r => r.DeletedAt == null && !r.IsVoided).ToList();
        var paid = validReceipts.Sum(r => r.Amount);
        var remaining = Math.Max(0m, s.Amount - paid);
        var status = paid <= 0m
            ? SaasPaymentScheduleStatus.UNPAID
            : paid >= s.Amount
                ? SaasPaymentScheduleStatus.PAID
                : SaasPaymentScheduleStatus.PARTIAL;

        return new SaasPaymentScheduleResponse
        {
            Id = s.Id,
            ContractId = s.ContractId,
            Title = s.Title,
            ServiceFrom = s.ServiceFrom,
            ServiceTo = s.ServiceTo,
            DueDate = s.DueDate,
            Amount = s.Amount,
            PaidAmount = paid,
            RemainingAmount = remaining,
            Status = status.ToString(),
            IsOverdue = remaining > 0m && s.DueDate < today,
            Notes = s.Notes,
            Receipts = includeReceipts
                ? s.Receipts
                    .Where(r => r.DeletedAt == null)
                    .OrderBy(r => r.ReceivedDate)
                    .ThenBy(r => r.Id)
                    .Select(SaasReceiptResponse.FromEntity)
                    .ToList()
                : [],
            CreatorId = s.CreatorId,
            CreatedAt = s.CreatedAt,
            LastModifierId = s.LastModifierId,
            LastModifiedAt = s.LastModifiedAt
        };
    }
}

public class SaasContractResponse
{
    public ulong Id { get; set; }
    public ulong? OpportunityId { get; set; }
    public string? OpportunityCode { get; set; }
    public ulong SubscriptionId { get; set; }
    public ulong ProductId { get; set; }
    public string? ProductCode { get; set; }
    public string? ProductName { get; set; }
    public ulong PartnerId { get; set; }
    public string? PartnerCode { get; set; }
    public string? PartnerName { get; set; }
    public string? RepresentativeName { get; set; }
    public List<PartnerContactResponse> Contacts { get; set; } = [];
    public decimal ContractValue { get; set; }
    public DateOnly SignedAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasBillingCycle BillingCycle { get; set; }
    public string Currency { get; set; } = "VND";
    public string TaxBasis => "NET_EXCLUDING_TAX";
    public SaasContractStatus Status { get; set; }
    public string? Notes { get; set; }
    public decimal ScheduledAmount { get; set; }
    public decimal UnscheduledAmount { get; set; }
    public decimal CollectedAmount { get; set; }
    public decimal OutstandingAmount { get; set; }
    public List<SaasPaymentScheduleResponse> PaymentSchedules { get; set; } = [];
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public static SaasContractResponse FromEntity(SaasContract c, DateOnly today, bool includeSchedules = false)
    {
        var activeSchedules = c.PaymentSchedules.Where(s => s.DeletedAt == null).ToList();
        var scheduled = activeSchedules.Sum(s => s.Amount);
        var collected = activeSchedules
            .SelectMany(s => s.Receipts)
            .Where(r => r.DeletedAt == null && !r.IsVoided)
            .Sum(r => r.Amount);

        return new SaasContractResponse
        {
            Id = c.Id,
            OpportunityId = c.OpportunityId,
            OpportunityCode = c.Opportunity?.Code,
            SubscriptionId = c.SubscriptionId,
            ProductId = c.ProductId,
            ProductCode = c.Product?.Code,
            ProductName = c.Product?.Name ?? c.Subscription?.ProductName,
            PartnerId = c.PartnerId,
            PartnerCode = c.Partner?.Code,
            PartnerName = c.Partner?.Name ?? c.Subscription?.CustomerName,
            RepresentativeName = c.Partner?.RepresentativeName,
            Contacts = c.Partner?.Contacts
                .Where(pc => pc.DeletedAt == null)
                .OrderBy(pc => pc.Name)
                .ThenBy(pc => pc.Id)
                .Select(pc => new PartnerContactResponse(
                    pc.Id, pc.PartnerId, pc.Name, pc.Title, pc.Phone, pc.Email, pc.Notes, pc.CreatedAt, pc.LastModifiedAt))
                .ToList() ?? [],
            ContractValue = c.ContractValue,
            SignedAt = c.SignedAt,
            StartDate = c.StartDate,
            EndDate = c.EndDate,
            BillingCycle = c.BillingCycle,
            Currency = c.Currency,
            Status = c.Status,
            Notes = c.Notes,
            ScheduledAmount = scheduled,
            UnscheduledAmount = Math.Max(0m, c.ContractValue - scheduled),
            CollectedAmount = collected,
            OutstandingAmount = Math.Max(0m, c.ContractValue - collected),
            PaymentSchedules = includeSchedules
                ? activeSchedules
                    .OrderBy(s => s.DueDate)
                    .ThenBy(s => s.Id)
                    .Select(s => SaasPaymentScheduleResponse.FromEntity(s, today, includeReceipts: true))
                    .ToList()
                : [],
            CreatorId = c.CreatorId,
            CreatedAt = c.CreatedAt,
            LastModifierId = c.LastModifierId,
            LastModifiedAt = c.LastModifiedAt
        };
    }
}

// --- Contract Queries & Commands ---

public record GetSaasContractsQuery(
    ulong? ProductId = null,
    ulong? PartnerId = null,
    ulong? SubscriptionId = null,
    SaasContractStatus? Status = null,
    DateOnly? From = null,
    DateOnly? To = null) : IRequest<AppResponse<List<SaasContractResponse>>>;

public record GetSaasContractDetailsQuery(ulong Id) : IRequest<AppResponse<SaasContractResponse>>;

public class CreateSaasContractCommand : IRequest<AppResponse<SaasContractResponse>>
{
    public ulong SubscriptionId { get; set; }
    public ulong? ProductId { get; set; }
    public ulong? PartnerId { get; set; }
    public decimal ContractValue { get; set; }
    public DateOnly SignedAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public string Currency { get; set => field = string.IsNullOrWhiteSpace(value) ? "VND" : value.Trim().ToUpperInvariant(); } = "VND";
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class CreateSaasContractCommandValidator : AbstractValidator<CreateSaasContractCommand>
{
    public CreateSaasContractCommandValidator()
    {
        RuleFor(x => x.SubscriptionId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.ProductId.HasValue);
        RuleFor(x => x.PartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.PartnerId.HasValue);
        RuleFor(x => x.ContractValue).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.SignedAt).Must(d => d.Year is >= 2000 and <= 2100);
        RuleFor(x => x.StartDate).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.StartDate.HasValue);
        RuleFor(x => x.EndDate).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.EndDate.HasValue);
        RuleFor(x => x.EndDate)
            .Must((req, end) => !req.StartDate.HasValue || end!.Value >= req.StartDate.Value)
            .WithMessage("endDate must be on or after startDate.")
            .When(x => x.EndDate.HasValue);
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.Currency).Matches("^[A-Z]{3}$");
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(n => n == null || !n.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}

public class UpdateSaasContractCommand : IRequest<AppResponse<SaasContractResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public decimal ContractValue { get; set; }
    public DateOnly SignedAt { get; set; }
    public DateOnly? StartDate { get; set; }
    public DateOnly? EndDate { get; set; }
    public SaasBillingCycle BillingCycle { get; set; } = SaasBillingCycle.MONTHLY;
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class UpdateSaasContractCommandValidator : AbstractValidator<UpdateSaasContractCommand>
{
    public UpdateSaasContractCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ContractValue).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.SignedAt).Must(d => d.Year is >= 2000 and <= 2100);
        RuleFor(x => x.StartDate).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.StartDate.HasValue);
        RuleFor(x => x.EndDate).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.EndDate.HasValue);
        RuleFor(x => x.EndDate)
            .Must((req, end) => !req.StartDate.HasValue || end!.Value >= req.StartDate.Value)
            .WithMessage("endDate must be on or after startDate.")
            .When(x => x.EndDate.HasValue);
        RuleFor(x => x.BillingCycle).IsInEnum();
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(n => n == null || !n.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}

public record CancelSaasContractCommand(ulong Id) : IRequest<AppResponse<SaasContractResponse>>;

// --- Payment Schedule Queries & Commands ---

public record GetSaasPaymentSchedulesQuery(ulong ContractId) : IRequest<AppResponse<List<SaasPaymentScheduleResponse>>>;

public class SaasPaymentScheduleWriteBase
{
    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public DateOnly? ServiceFrom { get; set; }
    public DateOnly? ServiceTo { get; set; }
    public DateOnly DueDate { get; set; }
    public decimal Amount { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class CreateSaasPaymentScheduleCommand : SaasPaymentScheduleWriteBase, IRequest<AppResponse<SaasPaymentScheduleResponse>>
{
    [JsonIgnore] public ulong ContractId { get; set; }
}

public class UpdateSaasPaymentScheduleCommand : SaasPaymentScheduleWriteBase, IRequest<AppResponse<SaasPaymentScheduleResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
}

public record DeleteSaasPaymentScheduleCommand(ulong Id) : IRequest<AppResponse>;

public class SaasPaymentScheduleWriteValidator<T> : AbstractValidator<T> where T : SaasPaymentScheduleWriteBase
{
    public SaasPaymentScheduleWriteValidator()
    {
        RuleFor(x => x.Title).NotEmpty().MaximumLength(250)
            .Must(t => !t.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"));
        RuleFor(x => x.DueDate).Must(d => d.Year is >= 2000 and <= 2100);
        RuleFor(x => x.ServiceFrom).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.ServiceFrom.HasValue);
        RuleFor(x => x.ServiceTo).Must(d => d!.Value.Year is >= 2000 and <= 2100).When(x => x.ServiceTo.HasValue);
        RuleFor(x => x.ServiceTo)
            .Must((req, to) => !req.ServiceFrom.HasValue || to!.Value >= req.ServiceFrom.Value)
            .WithMessage("serviceTo must be on or after serviceFrom.")
            .When(x => x.ServiceTo.HasValue);
        RuleFor(x => x.Amount).GreaterThan(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Notes).MaximumLength(1000)
            .Must(n => n == null || !n.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}

public class CreateSaasPaymentScheduleCommandValidator : SaasPaymentScheduleWriteValidator<CreateSaasPaymentScheduleCommand>
{
    public CreateSaasPaymentScheduleCommandValidator()
    {
        RuleFor(x => x.ContractId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}

public class UpdateSaasPaymentScheduleCommandValidator : SaasPaymentScheduleWriteValidator<UpdateSaasPaymentScheduleCommand>
{
    public UpdateSaasPaymentScheduleCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}

// --- Receipt Queries & Commands ---

public record GetSaasReceiptsQuery(ulong ScheduleId, bool IncludeVoided = false) : IRequest<AppResponse<List<SaasReceiptResponse>>>;

public class SaasReceiptWriteBase
{
    public DateOnly ReceivedDate { get; set; }
    public decimal Amount { get; set; }
    public string? Reference { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}

public class CreateSaasReceiptCommand : SaasReceiptWriteBase, IRequest<AppResponse<SaasReceiptResponse>>
{
    [JsonIgnore] public ulong PaymentScheduleId { get; set; }
}

public class UpdateSaasReceiptCommand : SaasReceiptWriteBase, IRequest<AppResponse<SaasReceiptResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
}

public class VoidSaasReceiptCommand : IRequest<AppResponse<SaasReceiptResponse>>
{
    [JsonIgnore] public ulong Id { get; set; }
    public string Reason { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}

public class SaasReceiptWriteValidator<T> : AbstractValidator<T> where T : SaasReceiptWriteBase
{
    public SaasReceiptWriteValidator()
    {
        RuleFor(x => x.ReceivedDate).Must(d => d.Year is >= 2000 and <= 2100);
        RuleFor(x => x.Amount).GreaterThan(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Reference).MaximumLength(100)
            .Must(r => r == null || !r.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Reference"));
        RuleFor(x => x.Notes).MaximumLength(1000)
            .Must(n => n == null || !n.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}

public class CreateSaasReceiptCommandValidator : SaasReceiptWriteValidator<CreateSaasReceiptCommand>
{
    public CreateSaasReceiptCommandValidator()
    {
        RuleFor(x => x.PaymentScheduleId).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}

public class UpdateSaasReceiptCommandValidator : SaasReceiptWriteValidator<UpdateSaasReceiptCommand>
{
    public UpdateSaasReceiptCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
    }
}

public class VoidSaasReceiptCommandValidator : AbstractValidator<VoidSaasReceiptCommand>
{
    public VoidSaasReceiptCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Reason).NotEmpty().MaximumLength(500)
            .Must(r => !r.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Reason"));
    }
}
