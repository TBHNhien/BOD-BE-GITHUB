using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IUserAiPermissionRepository : IBaseRepository<UserAiPermission>
{
    Task<List<string>> GetPermissionCodesByUserIdAsync(ulong userId, CancellationToken cancellationToken = default);
}
