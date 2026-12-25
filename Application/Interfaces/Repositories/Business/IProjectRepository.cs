using System.Linq.Expressions;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IProjectRepository : IBaseRepository<Project>
{
    Task<IPaginate<ProjectListItemResponse>> GetProjectPageAsync(
        Application.Handlers.Projects.Queries.GetProjects.GetProjectsQuery request,
        CancellationToken ct,
        Application.Handlers.Projects.Services.ProjectSuggestedCostContext? suggestedCostContext = null);
    Task<bool> HasPhaseDocumentsAsync(ulong phaseId, CancellationToken cancellationToken);
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<bool> CodeExistsAsync(string code, ulong excludeProjectId, CancellationToken cancellationToken = default);
    Task<Project?> GetForUpdateAsync(
        ulong id, bool includeConfiguration, bool includeIndustries, CancellationToken cancellationToken);
    Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken);
    Task<List<ProjectIndustryResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken);
    Task<IPaginate<ProjectProgressReportResponse>> GetProgressReportsAsync(
        ulong projectId, int page, int pageSize, CancellationToken cancellationToken);
    Task<IPaginate<ProjectFinanceResponse>> GetProjectFinancesAsync(
        ulong projectId, int page, int pageSize, CancellationToken cancellationToken);
    Task<ProjectFinanceResponse?> GetLatestProjectFinanceAsync(
        ulong projectId,
        CancellationToken cancellationToken,
        DateOnly? asOfDate = null,
        Application.Handlers.Projects.Services.ProjectSuggestedCostContext? suggestedCostContext = null);
    Task<List<ProjectProductResponse>> GetProjectProductsAsync(ulong projectId, CancellationToken cancellationToken);
    Task<List<ProjectSaasSubscriptionResponse>> GetProjectSaasSubscriptionsAsync(
        ulong projectId, ulong? availableForCustomerId, CancellationToken cancellationToken);
    Task<List<ProjectPartnerResponse>> GetProjectPartnersAsync(ulong projectId, CancellationToken cancellationToken);
    Task<bool> SyncPartnerLinksAsync(
        ulong projectId, ProjectPartnerLinkRequest[] items, CancellationToken cancellationToken);
    Task<Dictionary<string, int>> CountByStatusAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken);
    void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links);
    void MarkUpdated(Project project);
    Task<bool> LockCustomerAsync(ulong id, CancellationToken cancellationToken);
    Task<List<ProjectCustomerResponse>> GetCustomerLookupsAsync(
        bool? isDigitalTransformation, ulong? provinceId, string? status, bool? excludeDraft,
        CancellationToken cancellationToken);
    Task<ProjectContract?> GetContractAsync(ulong projectId, CancellationToken cancellationToken, bool tracked = false);
    void AddContract(ProjectContract contract);
    Task<ProjectPhase?> GetPhaseAsync(ulong projectId, ulong phaseId, CancellationToken cancellationToken, bool tracked = false);
    Task<List<ProjectPhaseResponse>> GetPhasesAsync(ulong projectId, CancellationToken cancellationToken);
    Task<ProjectPhaseResponse?> GetPhaseResponseAsync(ulong projectId, ulong phaseId, CancellationToken cancellationToken);
    Task<bool> HasPhaseConflictAsync(ulong projectId, ulong? phaseId, string code, int sequence, CancellationToken cancellationToken);
    Task<(string NextCode, int NextSequence)> GetNextPhaseIdentityAsync(ulong projectId, CancellationToken cancellationToken);
    void AddPhase(ProjectPhase phase);
    void RemovePhase(ProjectPhase phase);
    Task<bool> HasPhaseFinanceAsync(ulong phaseId, CancellationToken cancellationToken);
    Task<DateTime?> GetLatestProjectFinanceAtAsync(ulong projectId, CancellationToken cancellationToken);
    Task<ProjectPhaseFinance?> GetLatestPhaseFinanceAsync(ulong phaseId, CancellationToken cancellationToken, DateOnly? asOfDate = null);
    Task<IPaginate<ProjectPhaseFinanceResponse>> GetPhaseFinancesAsync(
        ulong phaseId, string? currency, int page, int pageSize, CancellationToken cancellationToken);
    void AddPhaseFinance(ProjectPhaseFinance finance);
    Task<List<Project>> GetDashboardProjectsAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken);
}
