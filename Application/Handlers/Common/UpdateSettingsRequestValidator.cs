using Application.Common.Constants;
using Application.Common.Models;
using Application.Handlers.Common;
using FluentValidation;

namespace Application.Handlers.Common;

public class UpdateSettingsRequestValidator : AbstractValidator<UpdateSettingsRequest>
{
    public UpdateSettingsRequestValidator()
    {
        RuleFor(x => x.Files)
            .Must(files => files == null || files.Count <= 1)
            .WithMessage(_ => MessageConstants.Common.OneFileIsAllowed);

        RuleForEach(x => x.Files)
            .ChildRules(file =>
            {
                file.RuleFor(x => x.Base64String)
                    .NotEmpty();

                file.RuleFor(x => x.FileName)
                    .NotEmpty();
            });

        RuleFor(x => x.Files)
            .Must(HaveAllowedExtensions)
            .When(x => x.Files != null)
            .WithMessage(_ => string.Format(MessageConstants.Common.OnlyExtensionsAreAllowed, AppConstants.AllowImageExtensions));

        RuleFor(x => x.Files)
            .Must(HaveValidSizes)
            .When(x => x.Files != null)
            .WithMessage(_ => string.Format(
                MessageConstants.Common.MaximumAllowedEachBase64FileSizeIs,
                AppConstants.MaxFileSizeInKiloBytes));
    }

    private static bool HaveAllowedExtensions(List<Base64FileDefinition>? files)
    {
        if (files == null) return true;

        var allowedExtensions = AppConstants.AllowImageExtensions
            .Split(',')
            .Select(x => x.Trim())
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

        return files.All(file =>
        {
            var extension = Path.GetExtension(file.FileName).TrimStart('.');
            return allowedExtensions.Contains(extension);
        });
    }

    private static bool HaveValidSizes(List<Base64FileDefinition>? files)
    {
        if (files == null) return true;

        var maxBase64Characters = (long)Math.Ceiling(AppConstants.MaxFileSizeInKiloBytes * 1024 * 4.0 / 3.0);
        return files.All(file => file.Base64String.Length <= maxBase64Characters);
    }
}
