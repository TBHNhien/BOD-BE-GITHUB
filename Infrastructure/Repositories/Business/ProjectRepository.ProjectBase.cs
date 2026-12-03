using System.Globalization;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Paginate;
using Domain.Entities.Business;
using Infrastructure.Paginate;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Repositories.Business;

public partial class ProjectRepository
{
    public async Task<bool> HasPhaseDocumentsAsync(ulong phaseId, CancellationToken ct)
    {
        var db = GetDbContext();
        return await db.ProjectContractAddendumPhases.AnyAsync(p => p.PhaseId == phaseId, ct) ||
            await db.ProjectSowVersionPhases.AnyAsync(p => p.PhaseId == phaseId, ct) ||
            await db.ProjectAcceptancePhases.AnyAsync(p => p.PhaseId == phaseId, ct);
    }
    public Task<decimal> GetAcceptedTotalAsync(ulong projectId, CancellationToken cancellationToken)
    {
        var db = GetDbContext();
        return db.ProjectAcceptancePhases.Where(p => p.ProjectId == projectId &&
            p.Acceptance.DeletedAt == null && p.Acceptance.Status == Domain.Enums.ProjectDocumentStatus.SIGNED &&
            !db.ProjectAcceptances.Any(a => a.ProjectId == projectId && a.ReplacesAcceptanceId == p.AcceptanceId && a.Status == Domain.Enums.ProjectDocumentStatus.SIGNED))
            .SumAsync(p => p.AcceptedValue ?? 0, cancellationToken);
    }
    public async Task<bool> LockCustomerAsync(ulong id, CancellationToken cancellationToken) =>
        await GetDbContext().Partners
            .FromSql($"""
                SELECT * FROM partners
                WHERE id = {checked((long)id)} AND is_customer AND deleted_at IS NULL
                FOR SHARE
                """)
            .Select(p => p.Id)
            .FirstOrDefaultAsync(cancellationToken) != 0;

    public Task<List<ProjectCustomerResponse>> GetCustomerLookupsAsync(CancellationToken cancellationToken) =>
        GetDbContext().Partners.AsNoTracking().Where(p => p.IsCustomer)
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new ProjectCustomerResponse(p.Id, p.Code, p.Name))
            .ToListAsync(cancellationToken);

    public Task<ProjectContract?> GetContractAsync(ulong projectId, CancellationToken cancellationToken, bool tracked = false)
    {
        var contracts = GetDbContext().ProjectContracts;
        return (tracked ? contracts.AsTracking() : contracts.AsNoTracking()).Include(c => c.Addenda).Include(c => c.Files).ThenInclude(f => f.File).Include(c => c.Project)
            .FirstOrDefaultAsync(c => c.Id == projectId, cancellationToken);
    }

    public void AddContract(ProjectContract contract) => GetDbContext().ProjectContracts.Add(contract);

    public Task<ProjectPhase?> GetPhaseAsync(
        ulong projectId, ulong phaseId, CancellationToken cancellationToken, bool tracked = false)
    {
        var phases = GetDbContext().ProjectPhases;
        return (tracked ? phases.AsTracking() : phases.AsNoTracking())
            .FirstOrDefaultAsync(p => p.ProjectId == projectId && p.Id == phaseId && p.Project.DeletedAt == null,
                cancellationToken);
    }

    public async Task<List<ProjectPhaseResponse>> GetPhasesAsync(ulong projectId, CancellationToken cancellationToken)
    {
        var rows = await PhaseRows(Phases(projectId).OrderBy(p => p.Sequence)).ToListAsync(cancellationToken);
        return rows.Select(ToPhaseResponse).ToList();
    }

    public async Task<ProjectPhaseResponse?> GetPhaseResponseAsync(
        ulong projectId, ulong phaseId, CancellationToken cancellationToken)
    {
        var row = await PhaseRows(Phases(projectId).Where(p => p.Id == phaseId)).FirstOrDefaultAsync(cancellationToken);
        return row == null ? null : ToPhaseResponse(row);
    }

    private IQueryable<ProjectPhase> Phases(ulong projectId) =>
        GetDbContext().ProjectPhases.AsNoTracking().Where(p => p.ProjectId == projectId && p.Project.DeletedAt == null);

    private static IQueryable<PhaseRow> PhaseRows(IQueryable<ProjectPhase> phases) =>
        phases.Select(p => new PhaseRow(p,
                p.Finances.OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).FirstOrDefault(),
                p.Project.Contract == null ? null : p.Project.Contract.Currency));

    private static ProjectPhaseResponse ToPhaseResponse(PhaseRow row) =>
        ProjectPhaseResponse.From(row.Phase, row.Finance == null
            ? null : ProjectPhaseFinanceResponse.From(row.Finance, row.Currency));

    private record PhaseRow(ProjectPhase Phase, ProjectPhaseFinance? Finance, string? Currency);

    public Task<bool> HasPhaseConflictAsync(
        ulong projectId, ulong? phaseId, string code, int sequence, CancellationToken cancellationToken) =>
        GetDbContext().ProjectPhases.AnyAsync(p => p.ProjectId == projectId && p.Id != phaseId &&
            (p.Code == code || p.Sequence == sequence), cancellationToken);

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

    public void AddPhase(ProjectPhase phase) => GetDbContext().ProjectPhases.Add(phase);

    public void RemovePhase(ProjectPhase phase) => GetDbContext().ProjectPhases.Remove(phase);

    public Task<bool> HasPhaseFinanceAsync(ulong phaseId, CancellationToken cancellationToken) =>
        GetDbContext().ProjectPhaseFinances.AnyAsync(f => f.PhaseId == phaseId, cancellationToken);

    public Task<DateTime?> GetLatestProjectFinanceAtAsync(ulong projectId, CancellationToken cancellationToken) =>
        GetDbContext().ProjectFinances.AsNoTracking().Where(f => f.ProjectId == projectId)
            .OrderByDescending(f => f.RecordedAt).Select(f => (DateTime?)f.RecordedAt).FirstOrDefaultAsync(cancellationToken);

    public Task<ProjectPhaseFinance?> GetLatestPhaseFinanceAsync(ulong phaseId, CancellationToken cancellationToken) =>
        PhaseSnapshots(phaseId).FirstOrDefaultAsync(cancellationToken);

    public Task<IPaginate<ProjectPhaseFinanceResponse>> GetPhaseFinancesAsync(
        ulong phaseId, string? currency, int page, int pageSize, CancellationToken cancellationToken) =>
        PhaseSnapshots(phaseId)
            .Select(f => new ProjectPhaseFinanceResponse(f.Id, f.PhaseId, f.AllocatedValue, f.BudgetCost,
                f.ActualCostCumulative, f.EstimatedRemainingCost, f.AcceptedAmountCumulative, f.RecognizedRevenueCumulative,
                f.ReceivedAmountCumulative, f.PaidCostCumulative, f.ExpectedPaymentDate, f.ExpectedPaymentAmount,
                f.Currency, f.RecordedAt, f.CreatedByUserId, f.Notes)
                { UpdateOrigin = f.UpdateOrigin, ChangeSetId = f.ChangeSetId, ProjectRevision = f.ProjectRevision,
                    SourceAcceptanceId = f.SourceAcceptanceId, SourceAddendumId = f.SourceAddendumId,
                    LastManualUpdatedAt = f.LastManualUpdatedAt, LastManualUpdatedByUserId = f.LastManualUpdatedByUserId,
                    ExpectedPaymentCondition = f.ExpectedPaymentCondition })
            .ToPaginateAsync(page, pageSize, cancellationToken: cancellationToken);

    private IOrderedQueryable<ProjectPhaseFinance> PhaseSnapshots(ulong phaseId) =>
        GetDbContext().ProjectPhaseFinances.AsNoTracking().Where(f => f.PhaseId == phaseId)
            .OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id);

    public void AddPhaseFinance(ProjectPhaseFinance finance) => GetDbContext().ProjectPhaseFinances.Add(finance);

    public Task<List<ProjectPhaseRollupInput>> GetPhaseRollupInputsAsync(
        ulong projectId, DateTime cutoff, CancellationToken cancellationToken) =>
        GetDbContext().ProjectPhases.AsNoTracking().Where(p => p.ProjectId == projectId)
            .Select(p => new ProjectPhaseRollupInput(p.Status, p.Finances.Where(f => f.RecordedAt <= cutoff)
                .OrderByDescending(f => f.RecordedAt).ThenByDescending(f => f.Id).FirstOrDefault()))
            .ToListAsync(cancellationToken);
}
