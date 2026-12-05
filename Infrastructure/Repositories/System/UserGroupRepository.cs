using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class UserGroupRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<UserGroup>(dbContextResolver), IUserGroupRepository
{
}