using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Queries.DownloadAopDocumentFile;

public sealed class DownloadAopDocumentFileQueryValidator : AbstractValidator<DownloadAopDocumentFileQuery>
{
    public DownloadAopDocumentFileQueryValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.FileId)
            .GreaterThan(0UL)
            .WithMessage(_ => L.Get("Aop_InvalidFileId"));
    }
}
