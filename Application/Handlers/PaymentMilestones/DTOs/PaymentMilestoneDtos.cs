using Application.Common.Constants;
using Domain.Entities.Business;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.PaymentMilestones.DTOs;

public class PaymentMilestoneResponse
{
    public ulong Id { get; set; }
    public ulong? ProjectId { get; set; }
    public string ProjectName { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public string Currency => "VND";
    public PaymentMilestoneStatus Status { get; set; }
    public DateOnly? PaidDate { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? Notes { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }
}

public class PaymentMilestoneWriteRequest
{
    public ulong? ProjectId { get; set; }
    public string ProjectName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string Title { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public DateOnly DueDate { get; set; }
    public decimal? Amount { get; set; }
    public PaymentMilestoneStatus Status { get; set; } = PaymentMilestoneStatus.PLANNED;
    public DateOnly? PaidDate { get; set; }
    public decimal? PaidAmount { get; set; }
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }

    internal void ApplyTo(PaymentMilestone milestone)
    {
        milestone.ProjectId = ProjectId;
        milestone.ProjectName = ProjectName;
        milestone.Title = Title;
        milestone.DueDate = DueDate;
        milestone.Amount = Amount;
        milestone.Status = Status;
        milestone.PaidDate = PaidDate;
        // A paid instalment with no figure entered is taken as paid in full.
        milestone.PaidAmount = Status == PaymentMilestoneStatus.PAID ? PaidAmount ?? Amount : PaidAmount;
        milestone.Notes = Notes;
    }
}

internal class PaymentMilestoneWriteRequestValidator : AbstractValidator<PaymentMilestoneWriteRequest>
{
    public PaymentMilestoneWriteRequestValidator()
    {
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ProjectName).NotEmpty().MaximumLength(255)
            .Must(name => !name.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("ProjectName"));
        RuleFor(x => x.Title).NotEmpty().MaximumLength(255)
            .Must(title => !title.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"));
        RuleFor(x => x.DueDate).Must(date => date.Year is >= 2000 and <= 2100)
            .WithMessage("DueDate year must be between 2000 and 2100.");
        RuleFor(x => x.Amount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.PaidDate)
            .Must(date => date == null || date.Value.Year is >= 2000 and <= 2100)
            .WithMessage("PaidDate year must be between 2000 and 2100.")
            .NotNull().When(x => x.Status == PaymentMilestoneStatus.PAID, ApplyConditionTo.CurrentValidator)
            .WithMessage("PaidDate is required for a paid milestone.");
        RuleFor(x => x.PaidAmount).GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
    }
}
