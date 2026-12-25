using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Partners.Queries.GetPartnerContacts;

public class GetPartnerContactsQueryValidator : AbstractValidator<GetPartnerContactsQuery>
{
    public GetPartnerContactsQueryValidator()
    {
        RuleFor(x => x.PartnerId)
            .GreaterThan(0UL).WithMessage(_ => MessageConstants.Common.InvalidValue);
    }
}
