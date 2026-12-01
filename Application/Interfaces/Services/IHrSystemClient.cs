using Application.Handlers.Hr.DTOs;

namespace Application.Interfaces.Services;

public interface IHrSystemClient
{
    Task<List<HrExternalDepartmentItem>> GetDepartmentsAsync(
        CancellationToken cancellationToken = default);

    Task<HrExternalEmployeePageData> GetEmployeesPageAsync(
        int page,
        int pageSize,
        DateTime? updatedSinceUtc,
        CancellationToken cancellationToken = default);
}
