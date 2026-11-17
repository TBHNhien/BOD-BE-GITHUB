using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.System;
public class AuditLogRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<AuditLog>(dbContextResolver), IAuditLogRepository
{

}