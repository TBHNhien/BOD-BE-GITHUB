using FluentValidation;

namespace Application.Handlers.CrmCustomers.Queries.GetCrmCustomer360;

public class GetCrmCustomer360QueryValidator : AbstractValidator<GetCrmCustomer360Query>
{
    public GetCrmCustomer360QueryValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0ul);
    }
}
