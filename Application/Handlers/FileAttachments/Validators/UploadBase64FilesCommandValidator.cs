using Application.Handlers.FileAttachments.Commands;
using Application.Handlers.FileAttachments.Commands.UploadBase64Files;
using FluentValidation;

namespace Application.Handlers.FileAttachments.Validators;

public class UploadBase64FilesCommandValidator : AbstractValidator<UploadBase64FilesCommand>
{
    public UploadBase64FilesCommandValidator()
    {
        RuleFor(x => x.Files)
            .NotNull()
            .NotEmpty();
    }
}
