using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class DigitalTransformationRevenueRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<DigitalTransformationRevenue>(dbContextResolver), IDigitalTransformationRevenueRepository
{
    public Task<bool> ExistsForProvinceAndPeriodAsync(
        ulong provinceId,
        DateOnly periodStart,
        ulong? excludeId = null,
        CancellationToken cancellationToken = default) =>
        AnyAsync(
            x => x.ProvinceId == provinceId
                 && x.PeriodStart == periodStart
                 && (!excludeId.HasValue || x.Id != excludeId.Value),
            cancellationToken);
}
