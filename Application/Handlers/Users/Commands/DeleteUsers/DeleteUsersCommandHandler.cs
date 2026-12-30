using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.System;
using Domain.Enums;
using MediatR;
using System.Net;

namespace Application.Handlers.Users.Commands.DeleteUsers;

public class DeleteUsersCommandHandler(
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IUserAccountService userAccountService,
    IUserPolicyCache userPolicyCache
) : IRequestHandler<DeleteUsersCommand, AppResponse>
{
    public async Task<AppResponse> Handle(DeleteUsersCommand request, CancellationToken cancellationToken)
    {
        var currentUserId = currentUserService.UserId;
        var isSuperAdministrator = currentUserService.IsSuperAdministrator;
        if (!currentUserId.HasValue) 
        {
            return AppResponse.Fail(MessageConstants.User.AuthenticationFailed); 
        }
        
        if (request.DeleteId == currentUserId.Value)
        {
            return AppResponse.Fail(MessageConstants.User.CannotDeleteSelf); 
        }

        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => x.Id.Equals(request.DeleteId),
            includes:
            [
                $"{nameof(ApplicationUser.UserRoles)}.{nameof(ApplicationUserRole.Role)}"
            ],
            cancellationToken: cancellationToken
        );

        if (dbUser == null) 
        {
            return AppResponse.Fail(MessageConstants.User.NotFound);
        }

        var targetIsSuperAdministrator = dbUser.UserRoles
            .Any(y => y.Role.Name == nameof(AppRoleEnum.SuperAdministrator));

        if (targetIsSuperAdministrator && !isSuperAdministrator)
        {
            return AppResponse.Fail(
                message: HttpStatusCode.Forbidden.ToString(),
                statusCode: HttpStatusCode.Forbidden);
        }

        if (!dbUser.IsActive || dbUser.DeletedAt.HasValue)
        {
            return AppResponse.Fail(MessageConstants.User.AlreadyDeleted);
        }

        userAccountService.Deactivate(dbUser, currentUserId.Value, DateTime.UtcNow);

        userRepository.Update(dbUser);
        await userRepository.SaveChangesAsync(cancellationToken);
        await userPolicyCache.ClearAsync(dbUser.Id);
        
        return AppResponse.Success(MessageConstants.User.DeleteSuccess);
    }
}
