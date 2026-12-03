using System.Net;
using Application.Handlers.Projects.DTOs;
using Application.Interfaces.Persistence;
using Application.Interfaces.Repositories.Business;
using Application.Interfaces.Repositories.System;
using Application.Interfaces.Services;
using Domain.Entities.Business;
using Domain.Enums;
using Domain.Exceptions;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService(
    IProjectDossierRepository dossier,
    IProjectRepository projects,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IDateTimeService clock,
    ICurrentOperationService operation,
    ProjectFinanceRollup rollup,
    IPolicyRepository policies)
{
    private const decimal MaxAmount = 99_999_999_999_999_999.99m;
    private DateOnly Today => DateOnly.FromDateTime(clock.SeaNow);
    private DateTime Now => ProjectFinanceRollup.ToDatabaseTime(clock.UtcNow);
    private static ProjectDossierException Conflict(string message) => new(409, message);
    private static ProjectDossierException Invalid(string message) => new(400, message);
    private static ProjectDossierException Missing(string message) => new(404, message);
    private static string? Text(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    private static string? Number(string? value) => Text(value)?.ToUpperInvariant();

    private Task<ProjectDossierMutationResponse> ExecuteAsync(ProjectDossierMutation request,
        Func<ProjectDossierState, ulong, CancellationToken, Task<ProjectDossierMutationResponse>> action, CancellationToken ct) =>
        unitOfWork.ExecuteInTransactionAsync(async token =>
        {
            if (currentUser.UserId is not { } actor || !await dossier.UserExistsAsync(actor, token))
                throw new ProjectDossierException(401, "Không xác định được người cập nhật.");
            if (await projects.GetForUpdateAsync(request.ProjectId, false, false, token) == null)
                throw Missing("Không tìm thấy dự án.");
            var state = (await dossier.LoadAsync(request.ProjectId, true, token))!;
            CheckRevision(state, request.ExpectedProjectRevision);
            if (request is ProjectDocumentActionRequest actionRequest &&
                (actionRequest.ReopenProject || actionRequest.ReopenPhaseIds.Count > 0))
            {
                await RequirePermissionAsync(Application.Common.Constants.Permissions.Project.DocumentCorrect);
                await RequirePermissionAsync(Application.Common.Constants.Permissions.Project.Update);
            }
            if (request is ProjectDocumentActionRequest { Allocations: not null })
                await RequirePermissionAsync(Application.Common.Constants.Permissions.Project.Update);
            operation.ChangeSetId ??= Guid.NewGuid();
            var result = await action(state, actor, token);
            if (Text(request.Reason) != null) state.Project.LastChangeReason = Text(request.Reason);
            state.Project.Revision++;
            await dossier.SaveAsync(token);
            return result with { ProjectRevision = state.Project.Revision };
        }, cancellationToken: ct);

    private async Task RequirePermissionAsync(string code)
    {
        if (currentUser.IsSuperAdministrator) return;
        if (currentUser.UserId is not { } id || !(await policies.GetAllPoliciesByUserId(id)).Contains(code))
            throw new ProjectDossierException(403, "Không có quyền thực hiện phần điều chỉnh này.");
    }

    private static void CheckRevision(ProjectDossierState state, long expected)
    {
        if (state.Project.Revision != expected)
            throw Conflict("Dự án đã được cập nhật. Hãy tải lại dữ liệu trước khi lưu.");
    }
    private static ProjectContract Contract(ProjectDossierState s) => s.Contract ?? throw Conflict("Dự án chưa có hợp đồng chính.");
    private ProjectContractTerms Terms(ProjectDossierState s, DateOnly? date = null) =>
        ProjectContractTerms.Resolve(Contract(s), s.Addenda, date ?? Today);
    private static ProjectContractAddendum Addendum(ProjectDossierState s, ulong id) =>
        s.Addenda.SingleOrDefault(a => a.Id == id) ?? throw Missing("Không tìm thấy phụ lục trong dự án.");
    private static ProjectSow Sow(ProjectDossierState s, ulong id) =>
        s.Sows.SingleOrDefault(a => a.Id == id) ?? throw Missing("Không tìm thấy SoW trong dự án.");
    private static ProjectSowVersion Version(ProjectDossierState s, ulong id, ulong? sowId = null) =>
        s.Sows.Where(a => sowId == null || a.Id == sowId).SelectMany(a => a.Versions).SingleOrDefault(a => a.Id == id)
        ?? throw Missing("Không tìm thấy phiên bản SoW trong hồ sơ và dự án.");
    private static ProjectAcceptance Acceptance(ProjectDossierState s, ulong id) =>
        s.Acceptances.SingleOrDefault(a => a.Id == id) ?? throw Missing("Không tìm thấy BBNT trong dự án.");
    private static ProjectPhase Phase(ProjectDossierState s, ulong id) =>
        s.Phases.SingleOrDefault(a => a.Id == id) ?? throw Missing("Không tìm thấy giai đoạn trong dự án.");

    private async Task CheckOwnerAsync(ulong? id, CancellationToken ct)
    {
        if (id.HasValue && !await dossier.UserExistsAsync(id.Value, ct)) throw Invalid("Người phụ trách không tồn tại.");
    }
    private async Task CheckNumberAsync(ProjectDocumentKind kind, ProjectDossierState s, string? value, ulong? except, CancellationToken ct)
    {
        var normalized = Number(value);
        if (normalized != null && await dossier.NumberExistsAsync(kind, s.Project.Id, normalized, except, ct))
            throw Conflict("Số hồ sơ đã được sử dụng trong dự án, kể cả hồ sơ đã hủy hoặc xóa.");
    }
    private static void CheckNumberRequired(string? value)
    {
        if (Text(value) == null) throw Invalid("Cần nhập số hồ sơ trước khi xác nhận.");
    }
    private static void Draft(ProjectDocumentStatus status)
    {
        if (status != ProjectDocumentStatus.DRAFT) throw Conflict("Chỉ được sửa hoặc xóa hồ sơ nháp.");
    }
    private static void Draft(ProjectSowVersionStatus status)
    {
        if (status != ProjectSowVersionStatus.DRAFT) throw Conflict("Chỉ được sửa hoặc xóa phiên bản nháp.");
    }
    private static void CanSign(ProjectDocumentStatus status)
    {
        if (status is not (ProjectDocumentStatus.DRAFT or ProjectDocumentStatus.PENDING_SIGNATURE))
            throw Conflict("Hồ sơ không ở trạng thái có thể ký.");
    }
    private void SignedDate(DateOnly? value)
    {
        if (value == null || value > Today) throw Invalid("Ngày ký bắt buộc và không được ở tương lai.");
    }
    private static void Evidence(bool hasFile, string? reason)
    {
        if (!hasFile && Text(reason) == null) throw Invalid("Cần bản ký/bằng chứng xác nhận hoặc lý do chưa bổ sung file.");
    }
    private static void Amount(decimal? value, string name, bool signed = false)
    {
        if (value is { } x && ((!signed && x < 0) || Math.Abs(x) > MaxAmount || decimal.Round(x, 2) != x))
            throw Invalid($"{name} không hợp lệ; tối đa 17 chữ số nguyên, hai chữ số thập phân.");
    }
    private void ValidateTerms(ProjectDossierState s)
    {
        // Validate every known effective boundary as well as today, including future reductions.
        foreach (var date in s.Addenda.Where(a => a.Status == ProjectDocumentStatus.SIGNED && a.EffectiveDate.HasValue)
                     .Select(a => a.EffectiveDate!.Value).Append(Today).Append(Contract(s).SignedDate ?? Today).Distinct())
        {
            var terms = Terms(s, date);
            Amount(terms.ContractValue, "Giá trị hợp đồng sau điều chỉnh");
            Amount(terms.TaxAmount, "Tiền thuế sau điều chỉnh");
            var accepted = ActiveAcceptances(s).Where(a => a.AcceptanceDate <= date).SelectMany(a => a.Phases).Sum(p => p.AcceptedValue ?? 0);
            if (accepted > terms.ContractValue) throw Conflict("Giá trị hợp đồng sau điều chỉnh thấp hơn tổng giá trị đã nghiệm thu.");
        }
    }
    private static List<ProjectAcceptance> ActiveAcceptances(ProjectDossierState s)
    {
        var signed = s.Acceptances.Where(a => a.Status == ProjectDocumentStatus.SIGNED).ToList();
        var replaced = signed.Where(a => a.ReplacesAcceptanceId.HasValue).Select(a => a.ReplacesAcceptanceId!.Value).ToHashSet();
        return signed.Where(a => !replaced.Contains(a.Id)).ToList();
    }
    private static decimal Accepted(ProjectDossierState s, ulong phaseId) => ActiveAcceptances(s)
        .SelectMany(a => a.Phases).Where(p => p.PhaseId == phaseId).Sum(p => p.AcceptedValue ?? 0);

    private static void RequireOpenProject(ProjectDossierState s)
    {
        if (s.Project.Status is nameof(ProjectStatus.ACCEPTED) or nameof(ProjectStatus.CANCELLED))
            throw Conflict("Cần mở lại dự án trước khi thay đổi phạm vi hoặc kế hoạch.");
    }
    private static void RequireReason(string? reason)
    {
        if (Text(reason) == null) throw Invalid("Cần nhập lý do cho thao tác điều chỉnh.");
    }
}
