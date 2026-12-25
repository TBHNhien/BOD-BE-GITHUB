using Application.Handlers.Projects.DTOs;
using Application.Handlers.Projects.Services;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;
using System.Globalization;
namespace Infrastructure.Repositories.Business;

public partial class ProjectRepository
{
    public Task<bool> HasPhaseDocumentsAsync(ulong phaseId, CancellationToken ct) => GetDbContext().ProjectDocuments.AnyAsync(d => d.PhaseId == phaseId, ct);
    public async Task<bool> LockCustomerAsync(ulong id, CancellationToken ct) => await GetDbContext().Partners
        .FromSql($"SELECT * FROM partners WHERE id = {checked((long)id)} AND is_customer AND deleted_at IS NULL FOR SHARE")
        .Select(p => p.Id).FirstOrDefaultAsync(ct) != 0;
    public Task<List<ProjectCustomerResponse>> GetCustomerLookupsAsync(
        bool? isDigitalTransformation, ulong? provinceId, string? status, bool? excludeDraft, CancellationToken ct)
    {
        var customers = GetDbContext().Partners.AsNoTracking()
            .Where(p => p.IsCustomer &&
                (!isDigitalTransformation.HasValue || p.IsDigitalTransformation == isDigitalTransformation.Value) &&
                (!provinceId.HasValue || p.ProvinceId == provinceId.Value) &&
                (isDigitalTransformation != true || p.Province != null));

        if (!string.IsNullOrWhiteSpace(status))
            customers = customers.Where(p => p.Status == status.Trim());
        if (excludeDraft == true)
            customers = customers.Where(p => p.Status.ToUpper() != "DRAFT");

        return customers
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProjectCustomerResponse(
                p.Id,
                p.Code,
                p.Name,
                p.IsDigitalTransformation,
                p.ProvinceId,
                p.Province != null ? p.Province.Name : null,
                p.RepresentativeName)).ToListAsync(ct);
    }
    public Task<ProjectContract?> GetContractAsync(ulong projectId, CancellationToken ct, bool tracked = false) =>
        (tracked ? GetDbContext().ProjectContracts.AsTracking() : GetDbContext().ProjectContracts.AsNoTracking())
        .Include(c => c.ValueReports).Include(c => c.Project).FirstOrDefaultAsync(c => c.Id == projectId, ct);
    public void AddContract(ProjectContract c) => GetDbContext().ProjectContracts.Add(c);
    public Task<ProjectPhase?> GetPhaseAsync(ulong projectId, ulong phaseId, CancellationToken ct, bool tracked = false) =>
        (tracked ? GetDbContext().ProjectPhases.AsTracking() : GetDbContext().ProjectPhases.AsNoTracking())
        .Include(p => p.Finances).Include(p => p.ProgressReports)
        .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.Id == phaseId && p.Project.DeletedAt == null, ct);
    public async Task<List<ProjectPhaseResponse>> GetPhasesAsync(ulong projectId, CancellationToken ct)
    {
        var rows = await GetDbContext().ProjectPhases.AsNoTracking().AsSplitQuery().Include(p => p.Project).Include(p => p.Finances)
            .Where(p => p.ProjectId == projectId && p.Project.DeletedAt == null).OrderBy(p => p.Sequence).ToListAsync(ct);
        return rows.Select(PhaseResponse).ToList();
    }
    private static ProjectPhaseResponse PhaseResponse(ProjectPhase phase)
    {
        var f = ProjectFinancials.Phase(phase, DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));
        return ProjectPhaseResponse.From(phase, f == null ? null : ProjectPhaseFinanceResponse.From(f));
    }
    public async Task<ProjectPhaseResponse?> GetPhaseResponseAsync(ulong projectId, ulong phaseId, CancellationToken ct)
    {
        var phase = await GetDbContext().ProjectPhases.AsNoTracking().Include(p => p.Project).Include(p => p.Finances)
            .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.Id == phaseId && p.Project.DeletedAt == null, ct);
        return phase == null ? null : PhaseResponse(phase);
    }
    public Task<bool> HasPhaseConflictAsync(ulong projectId, ulong? phaseId, string code, int sequence, CancellationToken ct) =>
        GetDbContext().ProjectPhases.AnyAsync(p => p.ProjectId == projectId && p.Id != phaseId && (p.Code == code || p.Sequence == sequence), ct);
    public async Task<(string NextCode, int NextSequence)> GetNextPhaseIdentityAsync(
        ulong projectId, CancellationToken cancellationToken)
    {
        var existing = await GetDbContext().ProjectPhases.AsNoTracking()
            .Where(p => p.ProjectId == projectId)
            .Select(p => new { p.Code, p.Sequence })
            .ToListAsync(cancellationToken);

        var existingCodes = new HashSet<string>(existing.Select(x => x.Code), StringComparer.OrdinalIgnoreCase);
        var nextCodeNumber = 1;
        foreach (var code in existingCodes)
        {
            if (code.StartsWith("PH-", StringComparison.OrdinalIgnoreCase) &&
                int.TryParse(code[3..], NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) &&
                parsed >= nextCodeNumber)
            {
                nextCodeNumber = parsed + 1;
            }
        }

        string nextCode;
        do
        {
            nextCode = $"PH-{nextCodeNumber:D2}";
            nextCodeNumber++;
        } while (existingCodes.Contains(nextCode));

        var nextSequence = existing.Count == 0 ? 1 : existing.Max(x => x.Sequence) + 1;
        return (nextCode, nextSequence);
    }


    public void AddPhase(ProjectPhase p) => GetDbContext().ProjectPhases.Add(p);
    public void RemovePhase(ProjectPhase p) => GetDbContext().ProjectPhases.Remove(p);
    public Task<bool> HasPhaseFinanceAsync(ulong phaseId, CancellationToken ct) => GetDbContext().ProjectPhaseFinances.AnyAsync(f => f.PhaseId == phaseId, ct);
    public Task<DateTime?> GetLatestProjectFinanceAtAsync(ulong projectId, CancellationToken ct) => GetDbContext().ProjectFinances.AsNoTracking()
        .Where(f => f.ProjectId == projectId).OrderByDescending(f => f.RecordedAt).Select(f => (DateTime?)f.RecordedAt).FirstOrDefaultAsync(ct);
    public async Task<ProjectPhaseFinance?> GetLatestPhaseFinanceAsync(ulong phaseId, CancellationToken ct, DateOnly? asOfDate = null)
    {
        var p = await GetDbContext().ProjectPhases.AsNoTracking().Include(p => p.Finances).FirstOrDefaultAsync(p => p.Id == phaseId, ct);
        return p == null ? null : ProjectFinancials.Phase(p, asOfDate is { } cutoff && cutoff < DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)) ? cutoff : DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7)));
    }
    public async Task<IPaginate<ProjectPhaseFinanceResponse>> GetPhaseFinancesAsync(ulong phaseId, string? currency, int page, int pageSize, CancellationToken ct) =>
        new Paginate<ProjectPhaseFinanceResponse>((await GetDbContext().ProjectPhaseFinances.AsNoTracking().Where(f => f.PhaseId == phaseId)
            .OrderByDescending(f => f.ReportDate).ThenByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).ToListAsync(ct))
            .Select(f => ProjectPhaseFinanceResponse.From(f)), page, pageSize, 1);
    public void AddPhaseFinance(ProjectPhaseFinance f) => GetDbContext().ProjectPhaseFinances.Add(f);
}
