using System.Linq.Expressions;
using Domain.Entities.System;

namespace Application.Interfaces.Repositories.System;

public interface IRoleRepository : IBaseRepository<ApplicationRole>
{
    public Task<List<ulong>> GetAdminRoleIds(CancellationToken cancellationToken = default);

    Task AcquireCodeAllocationLockAsync(CancellationToken cancellationToken);

    Task<ApplicationRole?> GetForDeleteAsync(ulong id, CancellationToken cancellationToken);

    #region UserRoles

    public Task<bool> AnyUserRolesAsync(
        Expression<Func<ApplicationUserRole, bool>>? predicate = null,
        CancellationToken cancellationToken = default
    );

    public Task<List<ApplicationUserRole>> GetUserRolesAsync(
        Expression<Func<ApplicationUserRole, bool>>? predicate = null,
        CancellationToken cancellationToken = default
    );

    public void AddUserRole(ApplicationUserRole userRole);

    public void AddUserRoleRange(List<ApplicationUserRole> userRoles);

    public void RemoveUserRoleRange(List<ApplicationUserRole> userRoles);

    #endregion
}
