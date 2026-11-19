using System.Linq.Expressions;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProjectRepository : IBaseRepository<Project>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Project?> GetForUpdateAsync(
        ulong id, bool includeConfiguration, bool includeIndustries, CancellationToken cancellationToken);
    Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken);
    Task<List<ProjectIndustryResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken);
    Task<IPaginate<ProjectProgressReportResponse>> GetProgressReportsAsync(
        ulong projectId, int page, int pageSize, CancellationToken cancellationToken);
    Task<Dictionary<string, int>> CountByStatusAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken);
    void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links);
    void MarkUpdated(Project project);
}
