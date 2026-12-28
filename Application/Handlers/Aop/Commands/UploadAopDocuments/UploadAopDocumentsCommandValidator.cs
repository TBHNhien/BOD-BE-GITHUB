using Application.Handlers.Aop.DTOs;
using FluentValidation;

namespace Application.Handlers.Aop.Commands.UploadAopDocuments;

public sealed class UploadAopDocumentsCommandValidator : AbstractValidator<UploadAopDocumentsCommand>
{
    public UploadAopDocumentsCommandValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(AopConstants.MinYear, AopConstants.MaxYear)
            .WithMessage($"Năm kế hoạch phải nằm trong khoảng {AopConstants.MinYear}–{AopConstants.MaxYear}.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12)
            .WithMessage("Tháng phải nằm trong khoảng 1–12.");

        RuleFor(x => x.OperationId)
            .NotEmpty()
            .WithMessage("OperationId không được rỗng.");

        RuleFor(x => x.Files)
            .NotNull()
            .Must(x => x is { Count: > 0 and <= AopConstants.MaxFilesPerUploadBatch })
            .WithMessage($"Mỗi lần tải lên phải có từ 1 đến {AopConstants.MaxFilesPerUploadBatch} file.");

        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file == null || file.Length <= 0 || file.FileName.Length > 255 || file.FileName.Contains('\0'))
            {
                context.AddFailure("File tải lên không hợp lệ hoặc bị rỗng.");
                return;
            }

            if (file.Length > AopConstants.MaxFileSizeBytes)
            {
                context.AddFailure($"File '{Path.GetFileName(file.FileName)}' vượt quá giới hạn 20 MB.");
                return;
            }

            if (!AopFileValidation.HasSupportedExtension(file))
            {
                context.AddFailure($"Định dạng file '{Path.GetFileName(file.FileName)}' không được hỗ trợ.");
                return;
            }

            if (!AopFileValidation.HasValidContent(file))
            {
                context.AddFailure($"Nội dung file '{Path.GetFileName(file.FileName)}' không khớp định dạng hoặc không an toàn.");
            }
        });
    }
}
