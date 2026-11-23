using Application.Common.Constants;
using Application.Common.Helpers;
using FluentValidation;

namespace Application.Handlers.FileAttachments.Commands.UploadFiles;

public class UploadFilesCommandValidator : AbstractValidator<UploadFilesCommand>
{
    public UploadFilesCommandValidator()
    {
        RuleFor(x => x.Files)
            .NotNull()
            .NotEmpty()
            .WithMessage(_ => MessageConstants.Validation.FilesRequired);

        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file != null)
            {
                var validationError = FileSecurityHelper.ValidateFile(file);
                if (validationError != null)
                {
                    context.AddFailure("File", validationError);
                }
            }
        });
    }
}
