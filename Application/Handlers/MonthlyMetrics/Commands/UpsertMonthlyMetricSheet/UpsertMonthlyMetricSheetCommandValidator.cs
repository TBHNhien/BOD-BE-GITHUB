using Application.Common.Constants;
using Domain.Enums;
using FluentValidation;

namespace Application.Handlers.MonthlyMetrics.Commands.UpsertMonthlyMetricSheet;

public class UpsertMonthlyMetricSheetCommandValidator : AbstractValidator<UpsertMonthlyMetricSheetCommand>
{
    public UpsertMonthlyMetricSheetCommandValidator()
    {
        RuleFor(x => x.PeriodStart)
            .Must(date => date.Day == 1).WithMessage("PeriodStart must be the first day of a month.")
            .Must(date => date.Year is >= 2000 and <= 2100).WithMessage("PeriodStart year must be between 2000 and 2100.");
        RuleFor(x => x.Section).IsInEnum();
        RuleFor(x => x.Values).NotNull();
        RuleFor(x => x.ClosingStatus).IsInEnum()
            .Must((command, status) => status == null || command.Section == MonthlyMetricSection.BALANCE_SHEET)
            .WithMessage("ClosingStatus applies to the BALANCE_SHEET section only.");
        RuleFor(x => x.Notes).MaximumLength(2000)
            .Must(notes => notes == null || !notes.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));

        RuleFor(x => x).Custom((command, context) =>
        {
            if (command.Values == null || !Enum.IsDefined(command.Section))
                return;

            foreach (var (code, value) in command.Values)
            {
                var field = $"Values.{code}";
                if (command.Section == MonthlyMetricSection.HR_METRICS &&
                    MonthlyMetricCatalog.TryParseOrgUnitMetricCode(code, out _))
                {
                    if (value is not { } deptAmount)
                        continue;
                    if (deptAmount < 0m || deptAmount > MonthlyMetricCatalog.MaxOrgUnitHeadcount)
                        context.AddFailure(field, $"'{code}' must be between 0 and {MonthlyMetricCatalog.MaxOrgUnitHeadcount}.");
                    else if (decimal.Truncate(deptAmount) != deptAmount)
                        context.AddFailure(field, $"'{code}' must be a whole number.");
                    continue;
                }

                var definition = MonthlyMetricCatalog.Find(command.Section, code);
                if (definition == null)
                {
                    context.AddFailure(field, $"'{code}' is not a figure of the {command.Section} section.");
                    continue;
                }

                if (value is not { } amount)
                    continue;
                if (amount < definition.Min || amount > definition.Max)
                    context.AddFailure(field, $"'{code}' must be between {definition.Min} and {definition.Max}.");
                else if (decimal.Round(amount, 2) != amount)
                    context.AddFailure(field, $"'{code}' accepts at most 2 decimal places.");
            }

            // Non-official staff = existing - official, so official can never exceed existing.
            if (command.Section == MonthlyMetricSection.HR_METRICS &&
                command.Values.GetValueOrDefault(MonthlyHeadcount.OfficialCode) is { } official &&
                !(official <= command.Values.GetValueOrDefault(MonthlyHeadcount.ExistingCode)))
                context.AddFailure($"Values.{MonthlyHeadcount.OfficialCode}",
                    "officialHeadcount requires existingHeadcount and must not exceed it.");

            // Money booked under "other" needs an explanation, as company expenses do.
            if (command.Section == MonthlyMetricSection.FINANCE && command.Notes == null &&
                (IsPositive(command, "revenueOther") || IsPositive(command, "cogsOther")))
                context.AddFailure(nameof(command.Notes), "Notes are required for a positive amount under the other source.");
        });
    }

    private static bool IsPositive(UpsertMonthlyMetricSheetCommand command, string code) =>
        command.Values.TryGetValue(code, out var value) && value > 0;
}
