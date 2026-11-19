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
    Task<IPaginate<ProjectFinanceResponse>> GetProjectFinancesAsync(
        ulong projectId, int page, int pageSize, CancellationToken cancellationToken);
    Task<ProjectFinanceResponse?> GetLatestProjectFinanceAsync(ulong projectId, CancellationToken cancellationToken);
    Task<List<ProjectProductResponse>> GetProjectProductsAsync(ulong projectId, CancellationToken cancellationToken);
    Task<List<ProjectPartnerResponse>> GetProjectPartnersAsync(ulong projectId, CancellationToken cancellationToken);
    Task<bool> SyncProductLinksAsync(
        ulong projectId, ProjectProductLinkRequest[] items, CancellationToken cancellationToken);
    Task<bool> SyncPartnerLinksAsync(
        ulong projectId, ProjectPartnerLinkRequest[] items, CancellationToken cancellationToken);
    Task<Dictionary<string, int>> CountByStatusAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken);
    void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links);
    void MarkUpdated(Project project);
}
