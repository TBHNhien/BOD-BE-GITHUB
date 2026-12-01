using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

internal static class ProjectValidationExtensions
{
    public static IRuleBuilderOptions<T, decimal?> ProjectAmount<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);

    public static IRuleBuilderOptions<T, string?> ProjectText<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule.MaximumLength(maxLength).Must(value => value == null || !value.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("{PropertyName}"));
}
