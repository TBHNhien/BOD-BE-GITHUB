using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class UserRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ApplicationUser>(dbContextResolver), IUserRepository
{
    public async Task<bool> ExistsIncludingDeletedAsync(
        string userName,
        string email,
        CancellationToken cancellationToken)
    {
        using var scope = GetDbContext().DisableSoftDelete();
        var normalizedUserName = userName.ToLowerInvariant();
        var normalizedEmail = email.ToLowerInvariant();
        return await AnyAsync(
            x => (x.UserName != null && x.UserName.ToLower() == normalizedUserName) ||
                 (x.Email != null && x.Email.ToLower() == normalizedEmail),
            cancellationToken);
    }
}
