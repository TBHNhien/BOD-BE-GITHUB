using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Services;
using Domain.Entities.System;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Handlers.Users.Commands.ChangePassword;

public class ChangePasswordCommandHandler(
    ICurrentUserService currentUserService,
    UserManager<ApplicationUser> userManager,
    IAuthService authService
) : IRequestHandler<ChangePasswordCommand, AppResponse>
{
    public async Task<AppResponse> Handle(ChangePasswordCommand request, CancellationToken cancellationToken)
    {
        var userId = currentUserService.UserId?.ToString();
        if (string.IsNullOrEmpty(userId))
            return AppResponse.Fail(MessageConstants.User.NotFound);

        var dbUser = await userManager.FindByIdAsync(userId);

        if (dbUser == null)
            return AppResponse.Fail(MessageConstants.User.NotFound);

        if (!await userManager.CheckPasswordAsync(dbUser, request.CurrentPassword))
            return AppResponse.Fail(MessageConstants.User.CurrentPassIncorrect);

        var result = await userManager.ChangePasswordAsync(
            dbUser,
            request.CurrentPassword,
            request.NewPassword
        );

        if (!result.Succeeded)
        {
            return AppResponse.Fail(result.Errors.Any(error => error.Code == nameof(IdentityErrorDescriber.PasswordMismatch))
                ? MessageConstants.User.CurrentPassIncorrect
                : MessageConstants.User.ChangePasswordFailed);
        }
        
        await authService.LogoutAsync(request.RefreshToken, cancellationToken);

        return AppResponse.Success(MessageConstants.User.ChangePasswordSuccessFully);
    }
}