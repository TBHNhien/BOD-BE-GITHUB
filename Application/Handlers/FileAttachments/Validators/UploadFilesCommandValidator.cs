using Application.Handlers.FileAttachments.Commands.UploadFiles;
using FluentValidation;

namespace Application.Handlers.FileAttachments.Validators;

public class UploadFilesCommandValidator : AbstractValidator<UploadFilesCommand>
{
    public UploadFilesCommandValidator()
    {
        RuleFor(x => x.Files)
            .NotNull()
            .NotEmpty();
    }
}
