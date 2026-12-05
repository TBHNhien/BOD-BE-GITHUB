using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.DeleteDigitalTransformationRevenue;

public class DeleteDigitalTransformationRevenueCommandValidator
    : AbstractValidator<DeleteDigitalTransformationRevenueCommand>
{
    public DeleteDigitalTransformationRevenueCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0UL).WithMessage("ID bản ghi không hợp lệ.");
    }
}
