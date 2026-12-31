using System.Net;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Identity;

namespace Application.Handlers.Users.Commands.ResetUserPassword;

public sealed class ResetUserPasswordCommandHandler(
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IAuthService authService
) : IRequestHandler<ResetUserPasswordCommand, AppResponse<string>>
{
    private const ulong SystemUserId = 1;

    public async Task<AppResponse<string>> Handle(ResetUserPasswordCommand request, CancellationToken cancellationToken)
    {
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Id == request.Id && x.DeletedAt == null,
            includes: [$"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"],
            cancellationToken: cancellationToken);

        if (dbUser == null)
            return AppResponse<string>.Fail(MessageConstants.User.NotFound, statusCode: HttpStatusCode.NotFound);

        var targetIsSuperAdministrator = dbUser.UserRoles
            .Any(x => string.Equals(x.Role.Code, nameof(AppRoleEnum.SuperAdministrator), StringComparison.OrdinalIgnoreCase));

        // Mật khẩu mặc định ai cũng biết: không đặt cho tài khoản hệ thống, và chỉ Super Admin được đặt cho Super Admin khác.
        if (dbUser.Id == SystemUserId || (targetIsSuperAdministrator && !currentUserService.IsSuperAdministrator))
            return AppResponse<string>.Fail(
                HttpStatusCode.Forbidden.ToString(), statusCode: HttpStatusCode.Forbidden);

        dbUser.PasswordHash = new PasswordHasher<ApplicationUser>().HashPassword(dbUser, AppConstants.DefaultPassword);
        dbUser.SecurityStamp = Guid.NewGuid().ToString();
        dbUser.ConcurrencyStamp = Guid.NewGuid().ToString();
        await userRepository.SaveChangesAsync(cancellationToken);

        await authService.RevokeUserSessionsAsync(dbUser.Id, cancellationToken);

        return AppResponse<string>.Success(AppConstants.DefaultPassword);
    }
}
