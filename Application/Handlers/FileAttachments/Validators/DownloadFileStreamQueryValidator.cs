using Application.Handlers.FileAttachments.Queries.DownloadFileStream;
using FluentValidation;

namespace Application.Handlers.FileAttachments.Validators;

public class DownloadFileStreamQueryValidator : AbstractValidator<DownloadFileStreamQuery>
{
    public DownloadFileStreamQueryValidator()
    {
        RuleFor(x => x.FileAttachmentId)
            .Must(id => id > 0UL);
    }
}
