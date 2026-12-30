using Application.Common.Constants;
using Application.Common.Helpers;
using Application.Common.Localization;
using Application.Handlers.Documents.Helpers;
using FluentValidation;

namespace Application.Handlers.Products.Commands.UploadProductDocuments;

public class UploadProductDocumentsCommandValidator : AbstractValidator<UploadProductDocumentsCommand>
{
    public UploadProductDocumentsCommandValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.ProductId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.Files).NotNull().Must(x => x is { Count: > 0 and <= 10 })
            .WithMessage(_ => L.Get("ProductDocument_UploadFileCountRange"));

        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file == null || file.Length is <= 0 or > 20 * 1024 * 1024 || file.FileName.Length > 255 || file.FileName.Contains('\0'))
            {
                context.AddFailure(MessageConstants.ProjectDossier.UploadFileInvalid);
                return;
            }

            if (OfficeUploadValidation.GetContentType(file.FileName, includePresentations: true) != null)
            {
                if (!OfficeUploadValidation.HasValidContent(file, includePresentations: true))
                    context.AddFailure(MessageConstants.ProjectDossier.OfficeFileInvalid);
            }
            else if (string.Equals(Path.GetExtension(file.FileName.Trim()), ".mp4", StringComparison.OrdinalIgnoreCase))
            {
                if (!DocumentFileValidation.HasValidContent(file))
                    context.AddFailure(MessageConstants.Document.FileInvalidContent);
            }
            else
            {
                var error = FileSecurityHelper.ValidateFile(file);
                if (error != null)
                    context.AddFailure(error);
            }
        });
    }
}
