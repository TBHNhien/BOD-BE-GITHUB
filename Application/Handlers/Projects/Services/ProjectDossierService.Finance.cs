using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    private ProjectPhaseFinance CopyFinance(ProjectDossierState s, ulong phaseId, ulong actor, ProjectFinanceUpdateOrigin origin,
        string? reason = null, ulong? acceptance = null, ulong? addendum = null)
    {
        s.LatestPhaseFinances.TryGetValue(phaseId, out var p);
        return new()
        {
            ProjectId = s.Project.Id, PhaseId = phaseId, Currency = Contract(s).Currency,
            AllocatedValue = p?.AllocatedValue, BudgetCost = p?.BudgetCost, ActualCostCumulative = p?.ActualCostCumulative,
            EstimatedRemainingCost = p?.EstimatedRemainingCost, AcceptedAmountCumulative = Accepted(s, phaseId),
            RecognizedRevenueCumulative = p?.RecognizedRevenueCumulative, ReceivedAmountCumulative = p?.ReceivedAmountCumulative,
            PaidCostCumulative = p?.PaidCostCumulative, ExpectedPaymentDate = p?.ExpectedPaymentDate,
            ExpectedPaymentAmount = p?.ExpectedPaymentAmount, ExpectedPaymentCondition = p?.ExpectedPaymentCondition,
            LastManualUpdatedAt = p?.LastManualUpdatedAt, LastManualUpdatedByUserId = p?.LastManualUpdatedByUserId,
            RecordedAt = Now, CreatedByUserId = actor, Notes = Text(reason), UpdateOrigin = origin,
            ChangeSetId = operation.ChangeSetId, ProjectRevision = s.Project.Revision + 1,
            SourceAcceptanceId = acceptance, SourceAddendumId = addendum
        };
    }

    private async Task RefreshFinanceAsync(ProjectDossierState s, ProjectFinanceUpdateOrigin origin, ulong actor,
        CancellationToken ct, ulong? sourceAcceptance = null, ulong? sourceAddendum = null, string? reason = null)
    {
        await dossier.SaveAsync(ct);
        await rollup.AppendAsync(s.Project, Contract(s), actor, Now, ct);
        var snapshot = s.Project.Finances.Last();
        snapshot.UpdateOrigin = origin; snapshot.ChangeSetId = operation.ChangeSetId;
        snapshot.ProjectRevision = s.Project.Revision + 1; snapshot.SourceAcceptanceId = sourceAcceptance;
        snapshot.SourceAddendumId = sourceAddendum; snapshot.TermsAsOfDate = Today; snapshot.Notes = Text(reason);
    }

    private async Task AppendAcceptanceSnapshotsAsync(ProjectDossierState s, IEnumerable<ulong> ids, ProjectAcceptance source,
        ulong actor, string? reason, CancellationToken ct)
    {
        foreach (var phaseId in ids)
        {
            // The cause may be a replacement that removed this phase; source FK therefore identifies the BBNT, not a line.
            var snapshot = CopyFinance(s, phaseId, actor, ProjectFinanceUpdateOrigin.ACCEPTANCE, reason, source.Id);
            projects.AddPhaseFinance(snapshot); s.LatestPhaseFinances[phaseId] = snapshot;
        }
        await RefreshFinanceAsync(s, ProjectFinanceUpdateOrigin.ACCEPTANCE, actor, ct, sourceAcceptance: source.Id, reason: reason);
    }

    public Task<ProjectDossierMutationResponse> UpdateFinanceAsync(ProjectFinanceUpdateRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            Phase(s, r.PhaseId); Contract(s);
            if (r.SpecifiedCount == 0) throw Invalid("Cần gửi ít nhất một trường số liệu cập nhật.");
            var f = CopyFinance(s, r.PhaseId, actor, ProjectFinanceUpdateOrigin.MANUAL, r.Notes);
            var previous = s.LatestPhaseFinances.GetValueOrDefault(r.PhaseId);
            if (r.Specifies(nameof(r.BudgetCost))) f.BudgetCost = r.BudgetCost;
            if (r.Specifies(nameof(r.ActualCostCumulative))) f.ActualCostCumulative = r.ActualCostCumulative;
            if (r.Specifies(nameof(r.EstimatedRemainingCost))) f.EstimatedRemainingCost = r.EstimatedRemainingCost;
            if (r.Specifies(nameof(r.RecognizedRevenueCumulative))) f.RecognizedRevenueCumulative = r.RecognizedRevenueCumulative;
            if (r.Specifies(nameof(r.ReceivedAmountCumulative))) f.ReceivedAmountCumulative = r.ReceivedAmountCumulative;
            if (r.Specifies(nameof(r.PaidCostCumulative))) f.PaidCostCumulative = r.PaidCostCumulative;
            if (r.Specifies(nameof(r.ExpectedPaymentDate))) f.ExpectedPaymentDate = r.ExpectedPaymentDate;
            if (r.Specifies(nameof(r.ExpectedPaymentAmount))) f.ExpectedPaymentAmount = r.ExpectedPaymentAmount;
            if (r.Specifies(nameof(r.ExpectedPaymentCondition))) f.ExpectedPaymentCondition = Text(r.ExpectedPaymentCondition);
            if (f.ExpectedPaymentAmount.HasValue != f.ExpectedPaymentDate.HasValue)
                throw Invalid("Ngày và số tiền dự kiến thu phải cùng có giá trị hoặc cùng để trống.");
            if (previous != null && (f.ActualCostCumulative < previous.ActualCostCumulative ||
                f.RecognizedRevenueCumulative < previous.RecognizedRevenueCumulative || f.ReceivedAmountCumulative < previous.ReceivedAmountCumulative ||
                f.PaidCostCumulative < previous.PaidCostCumulative)) RequireReason(r.Notes);
            f.LastManualUpdatedAt = Now; f.LastManualUpdatedByUserId = actor;
            projects.AddPhaseFinance(f); s.LatestPhaseFinances[r.PhaseId] = f;
            await RefreshFinanceAsync(s, ProjectFinanceUpdateOrigin.MANUAL, actor, token, reason: r.Notes);
            await dossier.SaveAsync(token);
            return new(f.Id, 0, "RECORDED", new { phaseId = r.PhaseId });
        }, ct);

    private async Task ApplyAllocationsAsync(ProjectDossierState s, List<ProjectAllocationItem> items, ulong actor, string? reason,
        CancellationToken ct, ulong? sourceAddendum = null)
    {
        var relevant = s.Phases.Where(p => p.Status != ProjectPhaseStatus.CANCELLED || s.LatestPhaseFinances.ContainsKey(p.Id)).Select(p => p.Id).ToHashSet();
        if (items.Count != items.Select(i => i.PhaseId).Distinct().Count() || !relevant.SetEquals(items.Select(i => i.PhaseId)))
            throw Invalid("Bảng phân bổ phải chứa đúng mỗi giai đoạn đang theo dõi một lần, gồm giai đoạn hủy còn lịch sử.");
        var total = 0m;
        foreach (var item in items)
        {
            Amount(item.AllocatedValue, "Giá trị phân bổ");
            total += item.AllocatedValue ?? 0;
            if (item.AllocatedValue < Accepted(s, item.PhaseId) || item.AllocatedValue == null && Accepted(s, item.PhaseId) > 0)
                throw Conflict("Phân bổ không được thấp hơn giá trị đã nghiệm thu của giai đoạn.");
            var previous = s.LatestPhaseFinances.GetValueOrDefault(item.PhaseId)?.AllocatedValue;
            if (previous.HasValue && item.AllocatedValue != previous) RequireReason(reason);
        }
        if (total > Terms(s).ContractValue) throw Conflict("Tổng phân bổ vượt giá trị hợp đồng hiện hành.");
        if (s.Project.Status == nameof(ProjectStatus.ACCEPTED) && (items.Any(i => i.AllocatedValue == null) || total != Terms(s).ContractValue))
            throw Conflict("Dự án đã nghiệm thu phải giữ phân bổ đầy đủ và khớp hợp đồng.");
        foreach (var item in items)
        {
            var snapshot = CopyFinance(s, item.PhaseId, actor, ProjectFinanceUpdateOrigin.ALLOCATION, reason, addendum: sourceAddendum);
            snapshot.AllocatedValue = item.AllocatedValue;
            projects.AddPhaseFinance(snapshot); s.LatestPhaseFinances[item.PhaseId] = snapshot;
        }
        await dossier.SaveAsync(ct);
    }

    public Task<ProjectDossierMutationResponse> UpdateAllocationsAsync(ProjectAllocationsRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            await ApplyAllocationsAsync(s, r.Items, actor, r.Reason, token);
            await RefreshFinanceAsync(s, ProjectFinanceUpdateOrigin.ALLOCATION, actor, token, reason: r.Reason);
            return new(s.Project.Id, 0, "ALLOCATED");
        }, ct);

    public Task<ProjectDossierMutationResponse> AcceptPhaseAsync(ProjectPhaseAcceptanceRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var p = Phase(s, r.PhaseId);
            if (r.Reopen)
            {
                RequireReason(r.Reason);
                if (p.Status != ProjectPhaseStatus.ACCEPTED) throw Conflict("Giai đoạn chưa nghiệm thu hoàn tất.");
                if (s.Project.Status == nameof(ProjectStatus.ACCEPTED))
                { s.Project.Status = nameof(ProjectStatus.ON_HOLD); s.Project.ActualEndDate = null; }
                p.Status = ProjectPhaseStatus.PENDING_ACCEPTANCE; p.AcceptedDate = null; p.FinalAcceptanceId = null; p.Notes = Text(r.Reason);
            }
            else
            {
                RequireOpenProject(s);
                var a = Acceptance(s, r.AcceptanceId);
                if (!ActiveAcceptances(s).Any(x => x.Id == a.Id) || !a.Phases.Any(x => x.PhaseId == p.Id && x.CompletesPhaseScope))
                    throw Conflict("Cần BBNT đã ký, đang được công nhận và xác nhận hoàn tất giai đoạn.");
                if (p.Status != ProjectPhaseStatus.PENDING_ACCEPTANCE || p.ProgressPercent != 100 || p.ActualStartDate == null)
                    throw Conflict("Giai đoạn phải đang chờ nghiệm thu, tiến độ 100% và có ngày bắt đầu thực tế.");
                if (a.AcceptanceDate < (p.ActualEndDate ?? p.ActualStartDate)) throw Invalid("Ngày nghiệm thu phải từ ngày hoàn thành thực tế trở đi.");
                var currentVersions = s.Sows.Where(x => x.CurrentVersionId != null).SelectMany(x => x.Versions.Where(v => v.Id == x.CurrentVersionId))
                    .Where(v => v.Phases.Any(l => l.PhaseId == p.Id)).Select(v => v.Id).ToHashSet();
                var covered = a.Phases.Single(x => x.PhaseId == p.Id).Sows.Select(x => x.SowVersionId).ToHashSet();
                if (!currentVersions.IsSubsetOf(covered)) throw Conflict("BBNT hoàn tất chưa viện dẫn đủ các SoW hiện hành của giai đoạn.");
                p.Status = ProjectPhaseStatus.ACCEPTED; p.AcceptedDate = a.AcceptanceDate; p.FinalAcceptanceId = a.Id;
            }
            await dossier.SaveAsync(token);
            return new(p.Id, 0, p.Status.ToString());
        }, ct);
}
