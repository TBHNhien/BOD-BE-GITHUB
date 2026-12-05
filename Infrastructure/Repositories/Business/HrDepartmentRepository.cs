using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class HrDepartmentRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<HrDepartment>(dbContextResolver), IHrDepartmentRepository
{
}
