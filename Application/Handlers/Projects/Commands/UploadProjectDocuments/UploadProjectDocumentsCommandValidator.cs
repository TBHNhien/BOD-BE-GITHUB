using Application.Common.Constants;
using System.IO.Compression;
using Application.Common.Helpers;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UploadProjectDocuments;

public class UploadProjectDocumentsCommandValidator : AbstractValidator<UploadProjectDocumentsCommand>
{
    public UploadProjectDocumentsCommandValidator()
    {
        RuleFor(x => x.OperationId).NotEmpty();
        RuleFor(x => x.ProjectId).InclusiveBetween(1UL, (ulong)long.MaxValue);
        RuleFor(x => x.ExpectedProjectRevision).GreaterThanOrEqualTo(0);
        RuleFor(x => x.Files).NotNull().Must(x => x is { Count: > 0 and <= 10 });
        RuleForEach(x => x.Files).Custom((file, context) =>
        {
            if (file == null || file.Length is <= 0 or > 20 * 1024 * 1024 || file.FileName.Length > 255 || file.FileName.Contains('\0'))
            { context.AddFailure(MessageConstants.ProjectDossier.UploadFileInvalid); return; }
            var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
            if (extension is ".docx" or ".xlsx")
            {
                if (file.Length < 22) { context.AddFailure(MessageConstants.ProjectDossier.OfficeFileInvalid); return; }
                try
                {
                    using var stream = file.OpenReadStream(); using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
                    if (zip.Entries.Count > 2000 || zip.Entries.Any(e => e.Length > 100 * 1024 * 1024) || zip.Entries.Sum(e => e.Length) > 100 * 1024 * 1024 ||
                        zip.GetEntry("[Content_Types].xml") == null ||
                        zip.GetEntry(extension == ".docx" ? "word/document.xml" : "xl/workbook.xml") == null ||
                        zip.Entries.Any(e => e.FullName.EndsWith("vbaProject.bin", StringComparison.OrdinalIgnoreCase)))
                        context.AddFailure(MessageConstants.ProjectDossier.OfficeFileInvalid);
                }
                catch (Exception e) when (e is InvalidDataException or ArgumentException or IOException)
                { context.AddFailure(MessageConstants.ProjectDossier.OfficeFileInvalid); }
            }
            else
            {
                var error = FileSecurityHelper.ValidateFile(file);
                if (error != null) context.AddFailure(error);
            }
        });
    }
}
