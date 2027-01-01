using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using MediatR;

namespace Application.Handlers.Users.Commands.UpdateCurrentUserProfile;

public class UpdateCurrentUserProfileCommandHandler(
    IUnitOfWork uow,
    IUserRepository userRepository,
    ICurrentUserService currentUserService,
    IUserAccountService userAccountService
) : IRequestHandler<UpdateCurrentUserProfileCommand, AppResponse>
{
    public async Task<AppResponse> Handle(UpdateCurrentUserProfileCommand request, CancellationToken cancellationToken)
    {
        var dbUser = await userRepository.FirstOrDefaultAsync(
            predicate: x => currentUserService.UserId == x.Id,
            cancellationToken: cancellationToken);

        if (dbUser == null)
        {
            return AppResponse.Fail(MessageConstants.User.CannotUpdateProfile);
        }

        if (!string.IsNullOrWhiteSpace(request.FirstName))
        {
            dbUser.FirstName = request.FirstName.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.LastName))
        {
            dbUser.LastName = request.LastName.Trim();
        }

        if (request.NickName != null)
        {
            dbUser.NickName = string.IsNullOrWhiteSpace(request.NickName) ? null : request.NickName.Trim();
        }

        if (request.SelfIntroduction != null)
        {
            dbUser.SelfIntroduction = string.IsNullOrWhiteSpace(request.SelfIntroduction) ? null : request.SelfIntroduction.Trim();
        }

        if (!string.IsNullOrWhiteSpace(request.Address))
        {
            dbUser.Address = request.Address;
        }

        if (!string.IsNullOrWhiteSpace(request.Cccd))
        {
            dbUser.Cccd = request.Cccd;
        }

        if (request.Birthday.HasValue)
        {
            dbUser.Birthday = request.Birthday.Value;
        }

        if (request.Gender.HasValue)
        {
            dbUser.Gender = request.Gender.Value;
        }

        if (request.Salutation.HasValue)
        {
            dbUser.Salutation = request.Salutation.Value;
        }

        if (request.MaritalStatus.HasValue)
        {
            dbUser.MaritalStatus = request.MaritalStatus.Value;
        }

        if (request.AvatarId.HasValue)
        {
            dbUser.AvatarId = request.AvatarId;
        }

        if (!string.IsNullOrWhiteSpace(request.PhoneNumber))
        {
            var normalizedPhoneNumber = userAccountService.NormalizePhoneNumber(request.PhoneNumber);

            if (normalizedPhoneNumber != dbUser.PhoneNumber)
            {
                var conflictType = await userAccountService.GetConflictTypeAsync(
                    excludedUserId: dbUser.Id,
                    normalizedUserName: null,
                    normalizedEmail: null,
                    normalizedPhoneNumber: normalizedPhoneNumber,
                    cancellationToken: cancellationToken);

                if (conflictType == UserAccountConflictType.PhoneNumber)
                {
                    return AppResponse.Fail(MessageConstants.User.PhoneExists);
                }
            }

            dbUser.PhoneNumber = normalizedPhoneNumber;
        }

        var result = await uow.ExecuteInTransactionAsync(async ct =>
        {
            dbUser.ConcurrencyStamp = Guid.NewGuid().ToString();
            return await userRepository.SaveChangesAsync(ct);
        }, cancellationToken: cancellationToken);

        return result >= 0
            ? AppResponse.Success(MessageConstants.User.Success)
            : AppResponse.Fail(MessageConstants.User.Fail);
    }
}
