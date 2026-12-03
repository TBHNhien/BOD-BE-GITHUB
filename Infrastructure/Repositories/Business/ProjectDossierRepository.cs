using System.Globalization;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Repositories.Business;
using Domain.Entities.Business;
using Domain.Entities.System;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public class ProjectDossierRepository(MebiCoreDbContext db) : IProjectDossierRepository
{
    public async Task<ProjectDossierState?> LoadAsync(ulong projectId, bool tracked, CancellationToken ct)
    {
        var project = await Query(db.Projects, tracked).FirstOrDefaultAsync(p => p.Id == projectId, ct);
        if (project == null) return null;
        var contract = await Query(db.ProjectContracts, tracked).Include(c => c.Files).ThenInclude(f => f.File)
            .FirstOrDefaultAsync(c => c.Id == projectId, ct);
        var phases = await Query(db.ProjectPhases, tracked).Where(p => p.ProjectId == projectId).OrderBy(p => p.Sequence).ToListAsync(ct);
        var addenda = await Query(db.ProjectContractAddenda, tracked).Where(p => p.ProjectId == projectId)
            .Include(a => a.Phases).Include(a => a.Files).ThenInclude(f => f.File).AsSplitQuery().ToListAsync(ct);
        var sows = await Query(db.ProjectSows, tracked).Where(p => p.ProjectId == projectId)
            .Include(s => s.Versions).ThenInclude(v => v.Phases)
            .Include(s => s.Versions).ThenInclude(v => v.Files).ThenInclude(f => f.File).AsSplitQuery().ToListAsync(ct);
        var acceptances = await Query(db.ProjectAcceptances, tracked).Where(p => p.ProjectId == projectId)
            .Include(a => a.Phases).ThenInclude(p => p.Sows).Include(a => a.Addenda)
            .Include(a => a.Files).ThenInclude(f => f.File).AsSplitQuery().ToListAsync(ct);
        var latest = await db.ProjectPhaseFinances.AsNoTracking().Where(f => f.ProjectId == projectId &&
            f.Id == db.ProjectPhaseFinances.Where(n => n.PhaseId == f.PhaseId)
                .OrderByDescending(n => n.RecordedAt).ThenByDescending(n => n.Id).Select(n => n.Id).First())
            .ToDictionaryAsync(f => f.PhaseId, ct);
        var finance = await db.ProjectFinances.AsNoTracking().Where(f => f.ProjectId == projectId)
            .OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).FirstOrDefaultAsync(ct);
        return new() { Project = project, Contract = contract, Phases = phases, Addenda = addenda,
            Sows = sows, Acceptances = acceptances, LatestPhaseFinances = latest, LatestFinance = finance };
    }

    private static IQueryable<T> Query<T>(DbSet<T> set, bool tracked) where T : class => tracked ? set.AsTracking() : set.AsNoTracking();

    public async Task<bool> NumberExistsAsync(ProjectDocumentKind kind, ulong projectId, string number, ulong? exceptId, CancellationToken ct)
    {
        using var scope = db.DisableSoftDelete();
        return kind switch
        {
            ProjectDocumentKind.ADDENDUM => await db.ProjectContractAddenda.AnyAsync(x => x.ProjectId == projectId && x.Id != exceptId && x.NormalizedNumber == number, ct),
            ProjectDocumentKind.SOW_VERSION => await db.ProjectSows.AnyAsync(x => x.ProjectId == projectId && x.Id != exceptId && x.NormalizedNumber == number, ct),
            ProjectDocumentKind.ACCEPTANCE => await db.ProjectAcceptances.AnyAsync(x => x.ProjectId == projectId && x.Id != exceptId && x.NormalizedNumber == number, ct),
            _ => false
        };
    }
    public Task<bool> UserExistsAsync(ulong userId, CancellationToken ct) => db.Users.AnyAsync(u => u.Id == userId, ct);
    public async Task<int> NextAddendumOrderAsync(ulong projectId, CancellationToken ct)
    {
        using var scope = db.DisableSoftDelete();
        return (await db.ProjectContractAddenda.Where(a => a.ProjectId == projectId).MaxAsync(a => (int?)a.ApplicationOrder, ct) ?? 0) + 1;
    }
    public async Task<string> NextSowNumberAsync(ulong projectId, CancellationToken ct)
    {
        using var scope = db.DisableSoftDelete();
        var existing = await db.ProjectSows.AsNoTracking()
            .Where(x => x.ProjectId == projectId && x.NormalizedNumber != null)
            .Select(x => x.NormalizedNumber!)
            .ToListAsync(ct);

        var existingSet = new HashSet<string>(existing, StringComparer.OrdinalIgnoreCase);
        var nextNumber = 1;
        foreach (var number in existingSet)
        {
            if (number.StartsWith("SOW-", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(number[4..], NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= nextNumber)
            {
                nextNumber = parsed + 1;
            }
        }

        string candidate;
        do
        {
            candidate = $"SOW-{nextNumber:D2}";
            nextNumber++;
        } while (existingSet.Contains(candidate));

        return candidate;
    }
    public async Task<int> NextSowVersionNumberAsync(ulong sowId, CancellationToken ct)
    {
        using var scope = db.DisableSoftDelete();
        return (await db.ProjectSowVersions.Where(a => a.SowId == sowId).MaxAsync(a => (int?)a.VersionNumber, ct) ?? 0) + 1;
    }
    public Task<FileAttachment?> GetFileAsync(ulong projectId, ulong fileId, CancellationToken ct) => db.FileAttachments
        .FirstOrDefaultAsync(f => f.Id == fileId && f.OwnerProjectId == projectId && f.AccessScope == FileAccessScope.PROJECT_PRIVATE, ct);
    public void AddAddendum(ProjectContractAddendum item) => db.ProjectContractAddenda.Add(item);
    public void AddSow(ProjectSow item) => db.ProjectSows.Add(item);
    public void AddVersion(ProjectSowVersion item) => db.ProjectSowVersions.Add(item);
    public void AddAcceptance(ProjectAcceptance item) => db.ProjectAcceptances.Add(item);
    public void DeleteAddendum(ProjectContractAddendum item) => db.ProjectContractAddenda.Remove(item);
    public void DeleteSow(ProjectSow item) => db.ProjectSows.Remove(item);
    public void DeleteVersion(ProjectSowVersion item) => db.ProjectSowVersions.Remove(item);
    public void DeleteAcceptance(ProjectAcceptance item) => db.ProjectAcceptances.Remove(item);
    public void RemoveAddendumPhase(ProjectContractAddendumPhase item) => db.ProjectContractAddendumPhases.Remove(item);
    public void RemoveSowPhase(ProjectSowVersionPhase item) => db.ProjectSowVersionPhases.Remove(item);
    public void RemoveAcceptancePhase(ProjectAcceptancePhase item) => db.ProjectAcceptancePhases.Remove(item);
    public void RemoveAcceptancePhaseSow(ProjectAcceptancePhaseSow item) => db.ProjectAcceptancePhaseSows.Remove(item);
    public void RemoveAcceptanceAddendum(ProjectAcceptanceAddendum item) => db.ProjectAcceptanceAddenda.Remove(item);
    public void RemoveContractFile(ProjectContractFile item) => db.ProjectContractFiles.Remove(item);
    public void RemoveAddendumFile(ProjectAddendumFile item) => db.ProjectAddendumFiles.Remove(item);
    public void RemoveSowFile(ProjectSowVersionFile item) => db.ProjectSowVersionFiles.Remove(item);
    public void RemoveAcceptanceFile(ProjectAcceptanceFile item) => db.ProjectAcceptanceFiles.Remove(item);
    public Task SaveAsync(CancellationToken ct) => db.SaveChangesAsync(ct);
}
