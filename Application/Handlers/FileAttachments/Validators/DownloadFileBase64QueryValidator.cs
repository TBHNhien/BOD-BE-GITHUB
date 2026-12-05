using Application.Handlers.FileAttachments.Queries.DownloadFileBase64;
using FluentValidation;

namespace Application.Handlers.FileAttachments.Validators;

public class DownloadFileBase64QueryValidator : AbstractValidator<DownloadFileBase64Query>
{
    public DownloadFileBase64QueryValidator()
    {
        RuleFor(x => x.FileAttachmentId)
            .Must(id => id > 0UL);
    }
}
