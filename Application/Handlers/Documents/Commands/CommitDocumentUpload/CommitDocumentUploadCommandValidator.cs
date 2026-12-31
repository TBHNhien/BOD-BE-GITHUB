using Application.Common.Constants;
using Application.Handlers.Documents.Helpers;
using FluentValidation;

namespace Application.Handlers.Documents.Commands.CommitDocumentUpload;

public class CommitDocumentUploadCommandValidator : AbstractValidator<CommitDocumentUploadCommand>
{
    public CommitDocumentUploadCommandValidator()
    {
        RuleFor(x => x.StorageKey)
            .NotEmpty().WithMessage("Thiếu mã khóa lưu trữ (StorageKey).")
            .MaximumLength(200).WithMessage("Mã khóa lưu trữ không hợp lệ.")
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("StorageKey"));

        RuleFor(x => x.FolderId)
            .GreaterThan(0UL).WithMessage("Thư mục không hợp lệ.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Tiêu đề tài liệu không được để trống.")
            .MaximumLength(300).WithMessage("Tiêu đề tài liệu không được vượt quá 300 ký tự.")
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Title"));

        RuleFor(x => x.Summary)
            .MaximumLength(2000).WithMessage("Mô tả tóm tắt không được vượt quá 2000 ký tự.")
            .Must(x => x == null || !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Summary"));

        RuleFor(x => x.FileName)
            .NotEmpty().WithMessage("Tên tệp không được để trống.")
            .MaximumLength(500).WithMessage("Tên tệp không được vượt quá 500 ký tự.")
            .Must(x => !x.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("FileName"))
            .Must(DocumentFileValidation.HasSupportedExtension).WithMessage(_ => MessageConstants.Document.FileInvalidType);

        RuleFor(x => x.AccessLevel)
            .IsInEnum().WithMessage("Mức truy cập tài liệu không hợp lệ.");

        RuleFor(x => x.Language).IsInEnum().WithMessage("Ngôn ngữ tài liệu không hợp lệ.");

        RuleFor(x => x.SortOrder)
            .GreaterThanOrEqualTo(0).WithMessage("Thứ tự hiển thị không được âm.");
    }
}
