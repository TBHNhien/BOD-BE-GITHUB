using Application.Common.Constants;
using FluentValidation;

namespace Application.Handlers.Users.Commands.UpdateUserAiPermissions;

public sealed class UpdateUserAiPermissionsCommandValidator : AbstractValidator<UpdateUserAiPermissionsCommand>
{
    public UpdateUserAiPermissionsCommandValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0UL);

        RuleFor(x => x.PermissionCodes)
            .NotNull();

        RuleForEach(x => x.PermissionCodes)
            .NotEmpty()
            .Must(code => Permissions.Ai.UserPermissionCodes.Contains(code.Trim()))
            .WithMessage((_, code) => $"Invalid AI user permission code: {code}");
    }
}
