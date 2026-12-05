using Application.Common.Constants;
using Domain.Entities.System;
using Domain.Enums;

namespace Application.Common.Helpers;

public static class AccountLoginGuard
{
    public static string? GetRejectionMessage(ApplicationUser user)
    {
        if (!user.IsActive || user.IsDeleted || user.Status == UserStatusEnum.Disabled)
            return MessageConstants.Auth.UserDisabled;

        return null;
    }
}
