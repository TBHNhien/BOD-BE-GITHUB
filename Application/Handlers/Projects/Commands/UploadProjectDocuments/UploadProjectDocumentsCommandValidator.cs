using Application.Common.Constants;
using Application.Common.Helpers;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UploadProjectDocuments;

public class UploadProjectDocumentsCommandValidator : AbstractValidator<UploadProjectDocumentsCommand>
{
    public UploadProjectDocumentsCommandValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Files).NotNull().Must(x => x is { Count: > 0 and <= 10 });
        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file == null || file.Length is <= 0 or > 20 * 1024 * 1024 || file.FileName.Length > 255 || file.FileName.Contains('\0'))
            { context.AddFailure(MessageConstants.ProjectDossier.UploadFileInvalid); return; }
            if (OfficeUploadValidation.GetContentType(file.FileName) != null)
            {
                if (!OfficeUploadValidation.HasValidContent(file))
                    context.AddFailure(MessageConstants.ProjectDossier.OfficeFileInvalid);
            }
            else
            {
                var error = FileSecurityHelper.ValidateFile(file);
                if (error != null) context.AddFailure(error);
            }
        });
    }
}
