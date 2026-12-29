using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.SaveAopPlan;

public sealed class SaveAopPlanCommandValidator : AbstractValidator<SaveAopPlanCommand>
{
    public SaveAopPlanCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.Payload)
            .NotNull()
            .WithMessage(_ => L.Get("Aop_MissingPayload"));

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.Months)
                .NotNull()
                .Must(m => m != null && m.Count == 12 && m.All(item => item != null))
                .WithMessage(_ => L.Get("Aop_MustHave12Months"))
                .Must(HaveDistinctMonths1To12)
                .WithMessage(_ => L.Get("Aop_MonthsMustBe1To12Unique"));

            RuleForEach(x => x.Payload.Months).ChildRules(month =>
            {
                month.RuleFor(m => m.Month)
                    .InclusiveBetween(1, 12)
                    .WithMessage(_ => L.Get("Aop_MonthIndexRange"));

                month.RuleFor(m => m.Note)
                    .MaximumLength(AopConstants.MaxNoteLength)
                    .When(m => m.Note != null)
                    .WithMessage(_ => L.Get("Aop_MonthNoteMaxLength", AopConstants.MaxNoteLength));

                month.RuleFor(m => m.Revenues)
                    .NotNull()
                    .Must(revs => revs != null && revs.All(r => r != null))
                    .WithMessage(_ => L.Get("Aop_InvalidRevenuesList"))
                    .Must(revs => revs == null || revs.Where(r => r != null)
                        .Select(r => r.SourceCode?.Trim().ToLowerInvariant())
                        .Distinct()
                        .Count() == revs.Count)
                    .WithMessage(_ => L.Get("Aop_DuplicateRevenueSourceInMonth"));

                month.RuleForEach(m => m.Revenues).ChildRules(rev =>
                {
                    rev.RuleFor(r => r.SourceCode)
                        .NotEmpty()
                        .Must(code => AopConstants.TryParseRevenueSource(code, out _))
                        .WithMessage(_ => L.Get("Aop_InvalidRevenueSourceCode"));

                    rev.RuleFor(r => r.AmountVnd)
                        .Must(v => AopConstants.TryParseNullableAmountVnd(v, out _))
                        .WithMessage(_ => L.Get("Aop_InvalidRevenueAmount", AopConstants.MaxAmountVnd));
                });

                month.RuleFor(m => m.Expenses)
                    .NotNull()
                    .Must(exps => exps != null && exps.All(e => e != null))
                    .WithMessage(_ => L.Get("Aop_InvalidExpensesList"))
                    .Must(exps => exps == null || exps.Where(e => e != null)
                        .Select(e => e.CategoryId)
                        .Distinct()
                        .Count() == exps.Count)
                    .WithMessage(_ => L.Get("Aop_DuplicateExpenseCategoryInMonth"));

                month.RuleForEach(m => m.Expenses).ChildRules(expense =>
                {
                    expense.RuleFor(e => e.CategoryId)
                        .GreaterThan(0UL)
                        .WithMessage(_ => L.Get("Aop_InvalidExpenseCategoryId"));

                    expense.RuleFor(e => e.AmountVnd)
                        .Must(v => AopConstants.TryParseNullableAmountVnd(v, out _))
                        .WithMessage(_ => L.Get("Aop_InvalidExpenseAmount", AopConstants.MaxAmountVnd));
                });
            });
        });
    }

    private static bool HaveDistinctMonths1To12(List<SaveAopPlanMonthInput>? months)
    {
        if (months == null || months.Count != 12)
            return false;

        var seen = new HashSet<int>();
        foreach (var m in months)
        {
            if (m == null || m.Month < 1 || m.Month > 12 || !seen.Add(m.Month))
                return false;
        }
        return true;
    }
}
