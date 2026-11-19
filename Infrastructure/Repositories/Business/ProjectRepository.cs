using System.Linq.Expressions;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProjectRepository(IDbContextResolver dbContextResolver)
    : BaseRepository<Project>(dbContextResolver), IProjectRepository
{
    public async Task<bool> CodeExistsAsync(
        string code, ulong? excludingId = null, CancellationToken cancellationToken = default)
    {
        // The unique index reserves codes of soft-deleted projects too.
        using var scope = GetDbContext().DisableSoftDelete();
        return await AnyAsync(x => x.Code == code && (!excludingId.HasValue || x.Id != excludingId.Value),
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
            orderby history.RecordedAt descending, history.Id descending
            let fullName = ((author!.LastName ?? "") + " " + (author.FirstName ?? "")).Trim()
            select new ProjectProgressReportResponse(
                history.Id, history.ProjectId, history.ProgressPercent, history.ScheduleStatus,
                history.Summary, history.Blockers, history.UpdatedByUserId,
                fullName != "" ? fullName : author!.UserName ?? author.Email, history.RecordedAt);

        return reports.ToPaginateAsync(page, pageSize, cancellationToken: cancellationToken);
    }

    public Task<Dictionary<string, int>> CountByStatusAsync(
        Expression<Func<Project, bool>> predicate, CancellationToken cancellationToken) =>
        GetDbContext().Projects.AsNoTracking()
            .Where(predicate)
            .GroupBy(p => p.Status)
            .Select(group => new { Status = group.Key, Count = group.Count() })
            .ToDictionaryAsync(group => group.Status, group => group.Count, cancellationToken);

    public void RemoveIndustryLinks(IEnumerable<ProjectIndustry> links) =>
        GetDbContext().ProjectIndustries.RemoveRange(links);

    public void MarkUpdated(Project project)
    {
        // Let the audit interceptor timestamp updates that only change configuration or industries.
        GetDbContext().Entry(project).Property(p => p.LastModifiedAt).IsModified = true;
    }
}
