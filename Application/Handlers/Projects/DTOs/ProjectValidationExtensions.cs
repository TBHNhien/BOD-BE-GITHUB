using Application.Common.Constants;
using Application.Common.Localization;
using Domain.Entities.Business;
using FluentValidation;

namespace Application.Handlers.Projects.DTOs;

internal static class ProjectValidationExtensions
{
    internal static void ConfigureLocalizedDisplayNames()
    {
        var previousResolver = ValidatorOptions.Global.DisplayNameResolver;
        ValidatorOptions.Global.DisplayNameResolver = (type, member, expression) =>
        {
            if (member != null && (type.Namespace?.StartsWith("Application.Handlers.Projects", StringComparison.Ordinal) == true ||
                                   type == typeof(ProjectPhase)))
            {
                var key = "ProjectField_" + member.Name;
                var label = L.Get(key);
                if (label != key) return label;
            }

            return previousResolver(type, member, expression);
        };
    }

    public static IRuleBuilderOptions<T, decimal?> ProjectAmount<T>(this IRuleBuilder<T, decimal?> rule) =>
        rule.GreaterThanOrEqualTo(0m).PrecisionScale(19, 2, true);

    public static IRuleBuilderOptions<T, string?> ProjectText<T>(this IRuleBuilder<T, string?> rule, int maxLength) =>
        rule.MaximumLength(maxLength).Must(value => value == null || !value.Contains('\0'))
            .WithMessage(_ => MessageConstants.Validation.NoNullCharacters("{PropertyName}"));
}
