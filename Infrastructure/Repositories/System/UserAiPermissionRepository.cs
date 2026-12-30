using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class UserAiPermissionRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<UserAiPermission>(dbContextResolver), IUserAiPermissionRepository
{
    private readonly IDbContextResolver _resolver = dbContextResolver;

    public Task<List<string>> GetPermissionCodesByUserIdAsync(ulong userId, CancellationToken cancellationToken = default)
    {
        var context = _resolver.Resolve<UserAiPermission>();
        return context.Set<UserAiPermission>()
            .AsNoTracking()
            .Where(x => x.UserId == userId)
            .Select(x => x.PermissionCode)
            .Distinct()
            .ToListAsync(cancellationToken);
    }
}
