using Application.Common.Localization;
using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.UploadAopDocuments;

public sealed class UploadAopDocumentsCommandValidator : AbstractValidator<UploadAopDocumentsCommand>
{
    public UploadAopDocumentsCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage(_ => L.Get("Aop_YearRange", AopConstants.MinYear, AopConstants.MaxYear));

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage(_ => L.Get("Aop_MonthRange"));

        RuleFor(x => x.OperationId)
            .NotEmpty()
            .WithMessage(_ => L.Get("Aop_OperationIdRequired"));

        RuleFor(x => x.Files)
            .NotNull()
            .Must(x => x is { Count: > 0 and <= AopConstants.MaxFilesPerUploadBatch })
            .WithMessage(_ => L.Get("Aop_UploadBatchLimit", AopConstants.MaxFilesPerUploadBatch));

        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file == null || file.Length <= 0 || file.FileName.Length > 255 || file.FileName.Contains('\0'))
            {
                context.AddFailure(L.Get("Aop_UploadFileInvalidOrEmpty"));
                return;
            }

            if (file.Length > AopConstants.MaxFileSizeBytes)
            {
                context.AddFailure(L.Get("Aop_UploadFileTooLarge", Path.GetFileName(file.FileName)));
                return;
            }

            if (!AopFileValidation.HasSupportedExtension(file))
            {
                context.AddFailure(L.Get("Aop_UploadFileUnsupportedFormat", Path.GetFileName(file.FileName)));
                return;
            }

            if (!AopFileValidation.HasValidContent(file))
            {
                context.AddFailure(L.Get("Aop_UploadFileInvalidContent", Path.GetFileName(file.FileName)));
            }
        });
    }
}
