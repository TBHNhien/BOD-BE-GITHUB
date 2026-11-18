using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProjectRepository : IBaseRepository<Project>
{
    Task<bool> CodeExistsAsync(string code, ulong? excludingId = null, CancellationToken cancellationToken = default);
    Task<Project?> GetForUpdateAsync(
        ulong id, bool includeConfiguration, bool includeIndustries, CancellationToken cancellationToken);
    Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken);
    Task<List<ProjectIndustryResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken);
    void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links);
    void MarkUpdated(Project project);
}
