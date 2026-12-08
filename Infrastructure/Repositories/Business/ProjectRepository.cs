using System.Linq.Expressions;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public partial class ProjectRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Project>(dbContextResolver), IProjectRepository
{
    public Task<bool> CodeExistsAsync(
        string code, CancellationToken cancellationToken = default) =>
        CodeExistsInternalAsync(code, null, cancellationToken);

    public Task<bool> CodeExistsAsync(
        string code, ulong excludeProjectId, CancellationToken cancellationToken = default) =>
        CodeExistsInternalAsync(code, excludeProjectId, cancellationToken);

    private async Task<bool> CodeExistsInternalAsync(
        string code, ulong? excludeProjectId, CancellationToken cancellationToken)
    {
        // The unique index reserves codes of soft-deleted projects too.
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(
            x => x.Code == code && (!excludeProjectId.HasValue || x.Id != excludeProjectId.Value),
            cancellationToken);
    }

    public async Task<Project?> GetForUpdateAsync(
        ulong id, bool includeConfiguration, bool includeIndustries, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        // Lock the root row before loading relationships so concurrent PUT and DELETE operations are serialized.
        var project = await db.Projects
            .FromSql($"SELECT * FROM projects WHERE id = {checked((long)id)} AND deleted_at IS NULL FOR UPDATE")
            .FirstOrDefaultAsync(cancellationToken);

        if (project != null)
        {
            var entry = db.Entry(project);
            if (includeConfiguration)
                await entry.Reference(p => p.Configuration).LoadAsync(cancellationToken);
            if (includeIndustries)
                await entry.Collection(p => p.ProjectIndustries).LoadAsync(cancellationToken);
        }

        return project;
    }

    public Task<int> CountIndustriesAsync(ulong[] ids, CancellationToken cancellationToken) =>
        GetDbContext().Industries.CountAsync(i => ids.Contains(i.Id), cancellationToken);

    public Task<List<ProjectIndustryResponse>> GetIndustryLookupsAsync(CancellationToken cancellationToken) =>
        GetDbContext().Industries.AsNoTracking()
            .OrderBy(i => i.Name).ThenBy(i => i.Id)
            .Select(i => new ProjectIndustryResponse(i.Id, i.Code, i.Name))
            .ToListAsync(cancellationToken);

    public Task<IPaginate<ProjectProgressReportResponse>> GetProgressReportsAsync(
        ulong projectId, int page, int pageSize, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        // Keep history visible after the reporting user's account is soft-deleted.
        var reports =
            from history in db.ProjectProgressHistories.AsNoTracking()
            where history.ProjectId == projectId
            join user in db.Users on history.UpdatedByUserId equals user.Id into authors
            from author in authors.DefaultIfEmpty()
            orderby history.ReportDate descending, history.RecordedAt descending, history.Id descending
            let fullName = ((author!.LastName ?? "") + " " + (author.FirstName ?? "")).Trim()
            select new ProjectProgressReportResponse(
                history.Id, history.ProjectId, history.ProgressPercent, history.ScheduleStatus,
                history.Summary, history.Blockers, history.UpdatedByUserId,
                fullName != "" ? fullName : author!.UserName ?? author.Email, history.RecordedAt)
            { ReportDate = history.ReportDate, PlannedProgressPercent = history.PlannedProgressPercent };

        return reports.ToPaginateAsync(page, pageSize, cancellationToken: cancellationToken);
    }

    public Task<Dictionary<string, int>> CountByStatusAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken) =>
        GetDbContext().Projects.AsNoTracking()
            .Where(predicate)
            .GroupBy(p => p.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);

    public async Task<IPaginate<ProjectFinanceResponse>> GetProjectFinancesAsync(ulong projectId, int page, int pageSize, CancellationToken ct) =>
        new Paginate<ProjectFinanceResponse>((await GetDbContext().ProjectFinances.AsNoTracking().Where(f => f.ProjectId == projectId)
            .OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).ToListAsync(ct)).Select(ProjectFinanceResponse.From), page, pageSize, 1);
    public async Task<ProjectFinanceResponse?> GetLatestProjectFinanceAsync(ulong projectId, CancellationToken ct, DateOnly? asOfDate = null)
    {
        var p = await new ProjectDossierRepository(GetDbContext()).LoadAsync(projectId, false, ct);
        return p == null ? null : ProjectFinanceResponse.From(Application.Handlers.Projects.Services.ProjectFinancials.Project(p, asOfDate is { } cutoff && cutoff < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) ? cutoff : DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7))));
    }
    public async Task<bool> SyncImplementationProductsAsync(ulong projectId, ProjectProductLinkRequest[] items, CancellationToken ct)
    {
        if (items.Any(i => i.RelationType != "IMPLEMENTATION")) return false;
        var other = await GetDbContext().ProjectProducts.AsNoTracking().Where(x => x.ProjectId == projectId && x.RelationType != "IMPLEMENTATION")
            .Select(x => new ProjectProductLinkRequest { ProductId = x.ProductId, RelationType = x.RelationType }).ToListAsync(ct);
        return await SyncProductLinksAsync(projectId, other.Concat(items).ToArray(), ct);
    }

    public Task<List<ProjectProductResponse>> GetProjectProductsAsync(
        ulong projectId, CancellationToken cancellationToken) =>
        GetDbContext().ProjectProducts.AsNoTracking()
            .Where(link => link.ProjectId == projectId)
            .OrderBy(link => link.ProductId).ThenBy(link => link.RelationType)
            .Select(link => new ProjectProductResponse(
                link.ProductId, link.Product.Code, link.Product.Name, link.RelationType))
            .ToListAsync(cancellationToken);

    public Task<List<ProjectPartnerResponse>> GetProjectPartnersAsync(
        ulong projectId, CancellationToken cancellationToken) =>
        GetDbContext().ProjectPartners.AsNoTracking()
            .Where(link => link.ProjectId == projectId)
            .OrderBy(link => link.PartnerId).ThenBy(link => link.RelationType)
            .Select(link => new ProjectPartnerResponse(
                link.PartnerId, link.Partner.Code, link.Partner.Name, link.RelationType, link.Notes))
            .ToListAsync(cancellationToken);

    public async Task<bool> SyncProductLinksAsync(
        ulong projectId, ProjectProductLinkRequest[] items, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var productIds = items.Select(item => checked((long)item.ProductId)).Distinct().ToArray();
        if (productIds.Length > 0)
        {
            // Hold shared row locks through commit so a target cannot be soft-deleted during sync.
            var existingIds = await db.Products
                .FromSql($"SELECT * FROM products WHERE id = ANY ({productIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .Select(product => product.Id)
                .ToListAsync(cancellationToken);
            if (existingIds.Count != productIds.Length)
                return false;
        }

        var existingLinks = await db.ProjectProducts.Where(link => link.ProjectId == projectId)
            .ToDictionaryAsync(link => (link.ProductId, link.RelationType), cancellationToken);

        foreach (var item in items)
        {
            if (!existingLinks.Remove((item.ProductId, item.RelationType)))
                db.ProjectProducts.Add(new ProjectProduct
                {
                    ProjectId = projectId,
                    ProductId = item.ProductId,
                    RelationType = item.RelationType
                });
        }

        db.ProjectProducts.RemoveRange(existingLinks.Values);
        return true;
    }

    public async Task<bool> SyncPartnerLinksAsync(
        ulong projectId, ProjectPartnerLinkRequest[] items, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        var partnerIds = items.Select(item => checked((long)item.PartnerId)).Distinct().ToArray();
        if (partnerIds.Length > 0)
        {
            var existingIds = await db.Partners
                .FromSql($"SELECT * FROM partners WHERE id = ANY ({partnerIds}) AND deleted_at IS NULL ORDER BY id FOR SHARE")
                .Select(partner => partner.Id)
                .ToListAsync(cancellationToken);
            if (existingIds.Count != partnerIds.Length)
                return false;
        }

        var existingLinks = await db.ProjectPartners.Where(link => link.ProjectId == projectId)
            .ToDictionaryAsync(link => (link.PartnerId, link.RelationType), cancellationToken);

        foreach (var item in items)
        {
            if (existingLinks.Remove((item.PartnerId, item.RelationType), out var link))
                link.Notes = item.Notes;
            else
                db.ProjectPartners.Add(new ProjectPartner
                {
                    ProjectId = projectId,
                    PartnerId = item.PartnerId,
                    RelationType = item.RelationType,
                    Notes = item.Notes
                });
        }

        db.ProjectPartners.RemoveRange(existingLinks.Values);
        return true;
    }

    public void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links) =>
        GetDbContext().ProjectIndustries.RemoveRange(links);

    public void MarkUpdated(Project project)
    {
        // Let the audit interceptor timestamp updates that only change configuration or industries.
        GetDbContext().Entry(project).Property(p => p.LastModifiedAt).IsModified = true;
    }
}
