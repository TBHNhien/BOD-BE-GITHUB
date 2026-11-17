using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class RolePolicyRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<RolePolicy>(dbContextResolver), IRolePolicyRepository
{
}