using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.DigitalTransformationRevenues.Commands.UpdateDigitalTransformationProvinces;

public class UpdateDigitalTransformationProvincesCommandValidator
    : AbstractValidator<UpdateDigitalTransformationProvincesCommand>
{
    public UpdateDigitalTransformationProvincesCommandValidator()
    {
        RuleFor(x => x.ProvinceIds)
            .NotNull();

        RuleForEach(x => x.ProvinceIds)
            .GreaterThan(0UL)
            .WithMessage(_ => MessageConstants.DigitalTransformation.InvalidProvinceId);
    }
}
