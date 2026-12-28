using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.SaveAopPlan;

public sealed class SaveAopPlanCommandValidator : AbstractValidator<SaveAopPlanCommand>
{
    public SaveAopPlanCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.Payload)
            .NotNull()
            .WithMessage("Thiếu dữ liệu kế hoạch (payload).");

        When(x => x.Payload != null, () =>
        {
            RuleFor(x => x.Payload.Months)
                .NotNull()
                .Must(m => m != null && m.Count == 12 && m.All(item => item != null))
                .WithMessage("Kế hoạch năm phải có đúng 12 tháng hợp lệ.")
                .Must(HaveDistinctMonths1To12)
                .WithMessage("Danh sách tháng phải đủ từ tháng 1 đến tháng 12 và không trùng lặp.");

            RuleForEach(x => x.Payload.Months).ChildRules(month =>
            {
                month.RuleFor(m => m.Month)
                    .InclusiveBetween(1, 12)
                    .WithMessage("Chỉ số tháng phải nằm trong khoảng 1–12.");

                month.RuleFor(m => m.Note)
                    .MaximumLength(AopConstants.MaxNoteLength)
                    .When(m => m.Note != null)
                    .WithMessage($"Ghi chú tháng không được vượt quá {AopConstants.MaxNoteLength} ký tự.");

                month.RuleFor(m => m.Revenues)
                    .NotNull()
                    .Must(revs => revs != null && revs.All(r => r != null))
                    .WithMessage("Danh sách doanh thu dự kiến không hợp lệ.")
                    .Must(revs => revs == null || revs.Where(r => r != null)
                        .Select(r => r.SourceCode?.Trim().ToLowerInvariant())
                        .Distinct()
                        .Count() == revs.Count)
                    .WithMessage("Không được trùng mảng doanh thu trong cùng một tháng.");

                month.RuleForEach(m => m.Revenues).ChildRules(rev =>
                {
                    rev.RuleFor(r => r.SourceCode)
                        .NotEmpty()
                        .Must(code => AopConstants.TryParseRevenueSource(code, out _))
                        .WithMessage("Mã mảng doanh thu không hợp lệ (chỉ nhận: project, saas, digital_transformation).");

                    rev.RuleFor(r => r.AmountVnd)
                        .Must(v => AopConstants.TryParseNullableAmountVnd(v, out _))
                        .WithMessage($"Số tiền doanh thu dự kiến phải là số nguyên VND không âm và không vượt quá {AopConstants.MaxAmountVnd:N0} đồng.");
                });

                month.RuleFor(m => m.Expenses)
                    .NotNull()
                    .Must(exps => exps != null && exps.All(e => e != null))
                    .WithMessage("Danh sách dự chi không hợp lệ.")
                    .Must(exps => exps == null || exps.Where(e => e != null)
                        .Select(e => e.CategoryId)
                        .Distinct()
                        .Count() == exps.Count)
                    .WithMessage("Không được trùng nhóm chi phí trong cùng một tháng.");

                month.RuleForEach(m => m.Expenses).ChildRules(expense =>
                {
                    expense.RuleFor(e => e.CategoryId)
                        .GreaterThan(0UL)
                        .WithMessage("Mã nhóm chi phí không hợp lệ.");

                    expense.RuleFor(e => e.AmountVnd)
                        .Must(v => AopConstants.TryParseNullableAmountVnd(v, out _))
                        .WithMessage($"Số tiền dự chi phải là số nguyên VND không âm và không vượt quá {AopConstants.MaxAmountVnd:N0} đồng.");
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
