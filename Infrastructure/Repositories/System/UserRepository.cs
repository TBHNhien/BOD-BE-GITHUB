using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class UserRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<ApplicationUser>(dbContextResolver), IUserRepository
{
}