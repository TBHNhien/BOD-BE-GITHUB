using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Documents.Queries.GetDocuments;

public class GetDocumentsQueryValidator : AbstractValidator<GetDocumentsQuery>
{
    public GetDocumentsQueryValidator()
    {
        RuleFor(x => x.FolderId).InclusiveBetween(1UL, (ulong)long.MaxValue).When(x => x.FolderId.HasValue);
        RuleFor(x => x.AccessLevel).IsInEnum().When(x => x.AccessLevel.HasValue);
        RuleFor(x => x.Language).IsInEnum();
        RuleFor(x => x.Source).IsInEnum().When(x => x.Source.HasValue);
        RuleFor(x => x.Page).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AppConstants.MaxPageSize);
    }
}
