using System.Linq.Expressions;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class RoleRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ApplicationRole>(dbContextResolver), IRoleRepository
{
    public async Task<List<ulong>> GetAdminRoleIds(CancellationToken cancellationToken = default)
    {
        var adminRoleIds = await AsNoTracking()
            .Where(x => x.Name == nameof(AppRoleEnum.SuperAdministrator))
            .Select(x => x.Id)
            .ToListAsync(cancellationToken);

        return adminRoleIds;
    }

    #region UserRoles

    public async Task<bool> AnyUserRolesAsync(
        Expression<Func<ApplicationUserRole, bool>>? predicate = null,
        CancellationToken cancellationToken = default
    )
    {
        var dbSetQueryable = GetDbContext().AppUserRoles.AsNoTracking();

        if (predicate != null) dbSetQueryable = dbSetQueryable.Where(predicate);

        var exists = await dbSetQueryable
            .AnyAsync(cancellationToken);

        return exists;
    }

    public async Task<List<ApplicationUserRole>> GetUserRolesAsync(
        Expression<Func<ApplicationUserRole, bool>>? predicate = null,
        CancellationToken cancellationToken = default
    )
    {
        var dbSetQueryable = GetDbContext().AppUserRoles.AsQueryable();

        if (predicate != null) dbSetQueryable = dbSetQueryable.Where(predicate);

        var userRoles = await dbSetQueryable
            .OrderByDescending(x => x.RoleId)
            .ToListAsync(cancellationToken);

        return userRoles;
    }

    public void AddUserRole(ApplicationUserRole userRole)
    {
        GetDbContext().AppUserRoles.Add(userRole);
    }

    public void AddUserRoleRange(List<ApplicationUserRole> userRoles)
    {
        GetDbContext().AppUserRoles.AddRange(userRoles);
    }

    public void RemoveUserRoleRange(List<ApplicationUserRole> userRoles)
    {
        GetDbContext().AppUserRoles.RemoveRange(userRoles);
    }

    #endregion
}