using Application.Common.Constants;
using Application.Handlers.Documents.Helpers;
using FluentValidation;

namespace Application.Handlers.Documents.Commands.InitDocumentUpload;

public class InitDocumentUploadCommandValidator : AbstractValidator<InitDocumentUploadCommand>
{
    public InitDocumentUploadCommandValidator()
    {
        RuleFor(x => x.FolderId)
            .GreaterThan(0UL).WithMessage("Thư mục không hợp lệ.");

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Tên tệp không được để trống.")
            .MaximumLength(500).WithMessage("Tên tệp không được vượt quá 500 ký tự.")
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("FileName"))
            .Must(DocumentFileValidation.HasSupportedExtension).WithMessage(_ => MessageConstants.Document.FileInvalidType);

        RuleFor(x => x.FileSize)
            .Must(DocumentFileValidation.HasValidDirectUploadSize)
            .WithMessage("Dung lượng tệp phải lớn hơn 0 và không vượt quá 1.5 GB.");

        RuleFor(x => x.AccessLevel)
            .IsInEnum().WithMessage("Mức truy cập tài liệu không hợp lệ.");

        When(x => x.DocumentId.HasValue, () =>
        {
            RuleFor(x => x.DocumentId!.Value)
                .GreaterThan(0UL).WithMessage("ID tài liệu không hợp lệ.");
        });
    }
}
