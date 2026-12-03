using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> SaveSowAsync(ProjectSowWriteRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            Contract(s);
            var sow = r.SowId.HasValue ? Sow(s, r.SowId.Value) : new ProjectSow { ProjectId = s.Project.Id };
            if (r.Specifies(nameof(r.Number)))
            {
                if (sow.CurrentVersionId.HasValue && Number(r.Number) != sow.NormalizedNumber)
                    throw Conflict("Không đổi số SoW đã có phiên bản xác nhận.");
                sow.Number = Text(r.Number); sow.NormalizedNumber = Number(r.Number);
            }
            if (!r.SowId.HasValue && Text(sow.Number) == null)
            {
                var generated = await dossier.NextSowNumberAsync(s.Project.Id, token);
                sow.Number = generated;
                sow.NormalizedNumber = Number(generated);
            }
            await CheckNumberAsync(ProjectDocumentKind.SOW_VERSION, s, sow.Number, r.SowId, token);
            if (!r.SowId.HasValue) { dossier.AddSow(sow); await dossier.SaveAsync(token); }
            ProjectSowVersion v;
            if (r.VersionId.HasValue) v = Version(s, r.VersionId.Value, sow.Id);
            else
            {
                if (sow.Versions.Any(x => x.Status is ProjectSowVersionStatus.DRAFT or ProjectSowVersionStatus.PENDING_CONFIRMATION))
                    throw Conflict("SoW đã có phiên bản nháp hoặc chờ xác nhận.");
                var previous = sow.Versions.SingleOrDefault(x => x.Id == sow.CurrentVersionId);
                v = previous == null ? new ProjectSowVersion() : CloneVersion(previous);
                v.ProjectId = s.Project.Id; v.SowId = sow.Id; v.Sow = sow;
                v.VersionNumber = await dossier.NextSowVersionNumberAsync(sow.Id, token);
                v.PreviousVersionId = previous?.Id;
                dossier.AddVersion(v);
            }
            Draft(v.Status); Patch(r, v);
            if (v.PlannedStartDate > v.PlannedEndDate) throw Invalid("Ngày kết thúc SoW phải từ ngày bắt đầu trở đi.");
            await CheckOwnerAsync(v.OwnerUserId, token);
            if (v.BasisAddendumId.HasValue) Addendum(s, v.BasisAddendumId.Value);
            if (r.Specifies(nameof(r.Phases)))
            {
                foreach (var old in v.Phases.Where(x => !r.Phases.Any(p => p.PhaseId == x.PhaseId)).ToList())
                { dossier.RemoveSowPhase(old); v.Phases.Remove(old); }
                foreach (var p in r.Phases)
                {
                    Phase(s, p.PhaseId);
                    var link = v.Phases.SingleOrDefault(x => x.PhaseId == p.PhaseId);
                    if (link == null) v.Phases.Add(new() { ProjectId = s.Project.Id, PhaseId = p.PhaseId, Notes = Text(p.Notes) });
                    else link.Notes = Text(p.Notes);
                }
            }
            await dossier.SaveAsync(token);
            return new(r.SowId.HasValue ? v.Id : sow.Id, 0, v.Status.ToString(), new { sowId = sow.Id, versionId = v.Id });
        }, ct);

    private static ProjectSowVersion CloneVersion(ProjectSowVersion v) => new()
    {
        Name = v.Name, Summary = v.Summary, OwnerUserId = v.OwnerUserId, BasisAddendumId = v.BasisAddendumId,
        ScopeText = v.ScopeText, OutOfScopeText = v.OutOfScopeText, DeliverablesText = v.DeliverablesText,
        AcceptanceCriteriaText = v.AcceptanceCriteriaText, CustomerResponsibilitiesText = v.CustomerResponsibilitiesText,
        PlannedStartDate = v.PlannedStartDate, PlannedEndDate = v.PlannedEndDate,
        OurSignerName = v.OurSignerName, OurSignerTitle = v.OurSignerTitle,
        CustomerSignerName = v.CustomerSignerName, CustomerSignerTitle = v.CustomerSignerTitle,
        Phases = v.Phases.Select(p => new ProjectSowVersionPhase { ProjectId = p.ProjectId, PhaseId = p.PhaseId, Notes = p.Notes }).ToList()
    };

    private void PrepareScopeChange(ProjectDossierState s, IEnumerable<ulong> ids, ProjectDocumentActionRequest r)
    {
        ReopenProjectForChange(s, r); RequireOpenProject(s);
        var closed = ids.Distinct().Select(id => Phase(s, id)).Where(p => p.Status == ProjectPhaseStatus.ACCEPTED).ToList();
        if (closed.Any(p => !r.ReopenPhaseIds.Contains(p.Id)))
            throw Conflict("Thay đổi ảnh hưởng giai đoạn đã nghiệm thu. Cần xác nhận mở lại các giai đoạn đó.");
        if (closed.Count > 0) RequireReason(r.Reason);
        foreach (var p in closed)
        {
            p.Status = ProjectPhaseStatus.PENDING_ACCEPTANCE;
            p.AcceptedDate = null; p.FinalAcceptanceId = null;
            p.Notes = Text(r.Reason);
        }
    }

    public Task<ProjectDossierMutationResponse> ActOnSowAsync(ProjectDocumentActionRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var sow = Sow(s, r.SowId ?? throw Invalid("Thiếu SoW."));
            if (r.DocumentId == 0 && r.Operation == ProjectDocumentOperation.DELETE)
            {
                if (sow.Versions.Any(v => v.ConfirmedAt.HasValue)) throw Conflict("Không xóa hồ sơ SoW đã từng xác nhận.");
                dossier.DeleteSow(sow); return new(sow.Id, 0, "DELETED");
            }
            var v = Version(s, r.DocumentId, sow.Id);
            switch (r.Operation)
            {
                case ProjectDocumentOperation.CONFIRM:
                    if (v.Status is not (ProjectSowVersionStatus.DRAFT or ProjectSowVersionStatus.PENDING_CONFIRMATION))
                        throw Conflict("Phiên bản không ở trạng thái có thể xác nhận.");
                    if (Text(sow.Number) == null)
                    {
                        var generated = await dossier.NextSowNumberAsync(s.Project.Id, token);
                        sow.Number = generated;
                        sow.NormalizedNumber = Number(generated);
                    }
                    CheckNumberRequired(sow.Number);
                    if (Contract(s).Status is not (ProjectContractStatus.SIGNED or ProjectContractStatus.EFFECTIVE))
                        throw Conflict("Cần hợp đồng đã ký trước khi xác nhận SoW.");
                    if (Text(v.Name) == null || Text(v.ScopeText) == null || Text(v.DeliverablesText) == null || Text(v.AcceptanceCriteriaText) == null || v.Phases.Count == 0)
                        throw Invalid("SoW cần tên, phạm vi, kết quả bàn giao, tiêu chí nghiệm thu và giai đoạn thực hiện.");
                    if (r.ConfirmationMethod == null || r.ConfirmationDate == null || r.ConfirmationDate > Today)
                        throw Invalid("Cần phương thức và ngày xác nhận hợp lệ.");
                    if (r.ConfirmationMethod == ProjectConfirmationMethod.SIGNED_DOCUMENT) SignedDate(r.SignedDate);
                    if (r.ConfirmationMethod == ProjectConfirmationMethod.OTHER && Text(r.ConfirmationDescription) == null)
                        throw Invalid("Cần diễn giải hình thức xác nhận khác.");
                    Evidence(v.Files.Any(f => r.ConfirmationMethod == ProjectConfirmationMethod.SIGNED_DOCUMENT
                        ? f.FileRole == ProjectDocumentFileRole.SIGNED_COPY
                        : f.FileRole == ProjectDocumentFileRole.CONFIRMATION_EVIDENCE), r.MissingSignedCopyReason);
                    if (v.BasisAddendumId is { } aId && Addendum(s, aId).Status != ProjectDocumentStatus.SIGNED)
                        throw Conflict("Phụ lục làm căn cứ chưa được ký.");
                    if (v.PreviousVersionId != sow.CurrentVersionId) throw Conflict("Phiên bản hiện hành đã thay đổi.");
                    var old = sow.Versions.SingleOrDefault(x => x.Id == sow.CurrentVersionId);
                    PrepareScopeChange(s, v.Phases.Select(p => p.PhaseId).Concat(old?.Phases.Select(p => p.PhaseId) ?? []), r);
                    if (v.Phases.Any(p => Phase(s, p.PhaseId).Status == ProjectPhaseStatus.CANCELLED))
                        throw Conflict("Không xác nhận phạm vi thực hiện mới vào giai đoạn đã hủy.");
                    v.Status = ProjectSowVersionStatus.CONFIRMED; v.ConfirmationMethod = r.ConfirmationMethod;
                    v.ConfirmationDate = r.ConfirmationDate; v.ConfirmationDescription = Text(r.ConfirmationDescription);
                    v.SignedDate = r.ConfirmationMethod == ProjectConfirmationMethod.SIGNED_DOCUMENT ? r.SignedDate : null;
                    v.MissingSignedCopyReason = Text(r.MissingSignedCopyReason); v.ConfirmedAt = Now; v.ConfirmedByUserId = actor;
                    sow.CurrentVersionId = v.Id;
                    break;
                case ProjectDocumentOperation.SUBMIT:
                    Draft(v.Status); v.Status = ProjectSowVersionStatus.PENDING_CONFIRMATION; break;
                case ProjectDocumentOperation.RETURN_TO_DRAFT:
                    if (v.Status != ProjectSowVersionStatus.PENDING_CONFIRMATION) throw Conflict("Phiên bản không đang chờ xác nhận.");
                    v.Status = ProjectSowVersionStatus.DRAFT; break;
                case ProjectDocumentOperation.CANCEL:
                    if (v.Status is not (ProjectSowVersionStatus.DRAFT or ProjectSowVersionStatus.PENDING_CONFIRMATION)) throw Conflict("Không thể hủy nháp này.");
                    v.Status = ProjectSowVersionStatus.CANCELLED; break;
                case ProjectDocumentOperation.DELETE:
                    Draft(v.Status); dossier.DeleteVersion(v); return new(v.Id, 0, "DELETED");
                case ProjectDocumentOperation.VOID:
                    RequireReason(r.Reason);
                    if (v.Status != ProjectSowVersionStatus.CONFIRMED || sow.CurrentVersionId != v.Id)
                        throw Conflict("Chỉ hủy xác nhận phiên bản đang áp dụng.");
                    if (ActiveAcceptances(s).SelectMany(a => a.Phases).SelectMany(p => p.Sows).Any(x => x.SowVersionId == v.Id))
                        throw Conflict("Phiên bản đang là căn cứ BBNT; cần điều chỉnh BBNT trước.");
                    var restored = sow.Versions.Where(x => x.Id != v.Id && x.Status == ProjectSowVersionStatus.CONFIRMED)
                        .OrderByDescending(x => x.VersionNumber).FirstOrDefault();
                    PrepareScopeChange(s, v.Phases.Select(p => p.PhaseId).Concat(restored?.Phases.Select(p => p.PhaseId) ?? []), r);
                    v.Status = ProjectSowVersionStatus.VOIDED; v.VoidReason = Text(r.Reason); v.VoidedAt = Now; v.VoidedByUserId = actor;
                    sow.CurrentVersionId = restored?.Id;
                    break;
                default: throw Invalid("Thao tác SoW không hợp lệ.");
            }
            return new(v.Id, 0, v.Status.ToString(), new { sowId = sow.Id, currentVersionId = sow.CurrentVersionId });
        }, ct);
}
