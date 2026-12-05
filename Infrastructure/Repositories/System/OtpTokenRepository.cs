using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;

public class OtpTokenRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<OtpToken>(dbContextResolver), IOtpTokenRepository
{
}