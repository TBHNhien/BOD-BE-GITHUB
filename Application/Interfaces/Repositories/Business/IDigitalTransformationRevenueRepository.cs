using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IDigitalTransformationRevenueRepository : IBaseRepository<DigitalTransformationRevenue>
{
    Task<bool> ExistsForProvinceAndPeriodAsync(
        ulong provinceId,
        DateOnly periodStart,
        ulong? excludeId = null,
        CancellationToken cancellationToken = default);
}
