using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Queries.GetDigitalTransformationRevenueDetails;

public class GetDigitalTransformationRevenueDetailsQueryValidator
    : AbstractValidator<GetDigitalTransformationRevenueDetailsQuery>
{
    public GetDigitalTransformationRevenueDetailsQueryValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID bản ghi không hợp lệ.");
    }
}
