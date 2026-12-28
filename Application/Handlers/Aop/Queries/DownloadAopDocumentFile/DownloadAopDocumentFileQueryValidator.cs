using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Queries.DownloadAopDocumentFile;

public sealed class DownloadAopDocumentFileQueryValidator : AbstractValidator<DownloadAopDocumentFileQuery>
{
    public DownloadAopDocumentFileQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .WithMessage("Mã file không hợp lệ.");
    }
}
