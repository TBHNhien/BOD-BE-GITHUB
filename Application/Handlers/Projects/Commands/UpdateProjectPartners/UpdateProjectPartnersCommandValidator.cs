using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using FluentValidation;

namespace Application.Handlers.Projects.Commands.UpdateProjectPartners;

public class UpdateProjectPartnersCommandValidator : AbstractValidator<UpdateProjectPartnersCommand>
{
    public UpdateProjectPartnersCommandValidator()
    {
        RuleFor(x => x.Id).InclusiveBetween(1UL, (ulong)long.MaxValue);

        RuleFor(x => x.Items).Cascade(CascadeMode.Stop).NotNull()
            .Must(items => items!.OfType<ProjectPartnerLinkRequest>()
                .GroupBy(item => (item.PartnerId, item.RelationType))
                .All(group => group.Count() == 1))
            .WithMessage(_ => MessageConstants.Validation.DuplicatePartnerLinks);

        RuleForEach(x => x.Items).NotNull().ChildRules(item =>
        {
            item.RuleFor(x => x.PartnerId).InclusiveBetween(1UL, (ulong)long.MaxValue);
            item.RuleFor(x => x.RelationType).NotEmpty().MaximumLength(50)
                .Must(type => !type.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("RelationType"));
            item.RuleFor(x => x.Notes).MaximumLength(2000)
                .Must(notes => notes == null || !notes.Contains('\0')).WithMessage(_ => MessageConstants.Validation.NoNullCharacters("Notes"));
        });
    }
}
