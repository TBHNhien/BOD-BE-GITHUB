using System.Globalization;
using System.Text.Json.Serialization;
using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

[JsonUnmappedMemberHandling(JsonUnmappedMemberHandling.Disallow)]
public sealed class ProjectPhaseCashMonthRequest
{
    public string Month { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public decimal? ReceivedAmount { get; set; }
    public decimal? PaidAmount { get; set; }

    internal static bool TryMonth(string? value, out DateOnly month)
    {
        month = default;
        return value is { Length: 7 } && DateOnly.TryParseExact(value + "-01", "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out month);
    }
}

internal sealed class ProjectPhaseCashMonthValidator : AbstractValidator<ProjectPhaseCashMonthRequest>
{
    public ProjectPhaseCashMonthValidator()
    {
        RuleFor(x => x.Month).Must(value => ProjectPhaseCashMonthRequest.TryMonth(value, out _))
            .WithMessage(_ => MessageConstants.ProjectDossier.CashMonthInvalid);
        RuleFor(x => x.ReceivedAmount).ProjectAmount();
        RuleFor(x => x.PaidAmount).ProjectAmount();
        RuleFor(x => x).Must(x => x.ReceivedAmount.HasValue || x.PaidAmount.HasValue)
            .WithMessage(_ => MessageConstants.ProjectDossier.CashMonthAmountRequired);
    }
}

public record ProjectPhaseCashMonthResponse(string Month, decimal? ReceivedAmount, decimal? PaidAmount,
    DateTime RecordedAt);
