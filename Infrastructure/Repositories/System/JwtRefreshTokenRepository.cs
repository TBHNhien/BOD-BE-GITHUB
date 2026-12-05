using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class JwtRefreshTokenRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<JwtRefreshToken>(dbContextResolver), IJwtRefreshTokenRepository
{
}