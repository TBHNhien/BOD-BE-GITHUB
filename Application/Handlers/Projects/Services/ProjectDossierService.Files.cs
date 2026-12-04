using Application.Common.Constants;
using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Enums;

namespace Application.Handlers.Projects.Services;

public partial class ProjectDossierService
{
    public Task<ProjectDossierMutationResponse> ManageFileAsync(ProjectDocumentFileRequest r, CancellationToken ct) =>
        ExecuteAsync(r, async (s, actor, token) =>
        {
            var file = await dossier.GetFileAsync(s.Project.Id, r.FileId, token) ?? throw Missing(MessageConstants.ProjectDossier.PrivateFileProjectMismatch);
            switch (r.Kind)
            {
                case ProjectDocumentKind.CONTRACT:
                    var c = Contract(s);
                    if (r.Remove)
                    {
                        if (c.Status != ProjectContractStatus.DRAFT) throw Conflict(MessageConstants.ProjectDossier.ConfirmedContractFileRemovalNotAllowed);
                        var old = c.Files.SingleOrDefault(f => f.FileAttachmentId == file.Id) ?? throw Missing(MessageConstants.ProjectDossier.ContractFileNotAttached);
                        dossier.RemoveContractFile(old);
                    }
                    else
                    {
                        if (c.Files.Any(f => f.FileAttachmentId == file.Id)) throw Conflict(MessageConstants.ProjectDossier.FileAlreadyAttached);
                        CheckFileRole(c.Status != ProjectContractStatus.DRAFT, r.FileRole);
                        c.Files.Add(new() { ProjectId = s.Project.Id, File = file, FileAttachmentId = file.Id, FileRole = r.FileRole, Caption = Text(r.Caption), AttachedAt = Now, AttachedByUserId = actor });
                    }
                    break;
                case ProjectDocumentKind.ADDENDUM:
                    var a = Addendum(s, r.DocumentId);
                    if (r.Remove)
                    {
                        Draft(a.Status);
                        var old = a.Files.SingleOrDefault(f => f.FileAttachmentId == file.Id) ?? throw Missing(MessageConstants.ProjectDossier.AddendumFileNotAttached);
                        dossier.RemoveAddendumFile(old);
                    }
                    else
                    {
                        if (a.Files.Any(f => f.FileAttachmentId == file.Id)) throw Conflict(MessageConstants.ProjectDossier.FileAlreadyAttached);
                        CheckFileRole(a.Status != ProjectDocumentStatus.DRAFT, r.FileRole);
                        a.Files.Add(new() { ProjectId = s.Project.Id, File = file, FileAttachmentId = file.Id, FileRole = r.FileRole, Caption = Text(r.Caption), AttachedAt = Now, AttachedByUserId = actor });
                    }
                    break;
                case ProjectDocumentKind.SOW_VERSION:
                    var v = Version(s, r.DocumentId, r.SowId);
                    if (r.Remove)
                    {
                        Draft(v.Status);
                        var old = v.Files.SingleOrDefault(f => f.FileAttachmentId == file.Id) ?? throw Missing(MessageConstants.ProjectDossier.SowVersionFileNotAttached);
                        dossier.RemoveSowFile(old);
                    }
                    else
                    {
                        if (v.Files.Any(f => f.FileAttachmentId == file.Id)) throw Conflict(MessageConstants.ProjectDossier.FileAlreadyAttached);
                        CheckFileRole(v.Status != ProjectSowVersionStatus.DRAFT, r.FileRole);
                        v.Files.Add(new() { ProjectId = s.Project.Id, File = file, FileAttachmentId = file.Id, FileRole = r.FileRole, Caption = Text(r.Caption), AttachedAt = Now, AttachedByUserId = actor });
                    }
                    break;
                case ProjectDocumentKind.ACCEPTANCE:
                    var b = Acceptance(s, r.DocumentId);
                    if (r.Remove)
                    {
                        Draft(b.Status);
                        var old = b.Files.SingleOrDefault(f => f.FileAttachmentId == file.Id) ?? throw Missing(MessageConstants.ProjectDossier.AcceptanceFileNotAttached);
                        dossier.RemoveAcceptanceFile(old);
                    }
                    else
                    {
                        if (b.Files.Any(f => f.FileAttachmentId == file.Id)) throw Conflict(MessageConstants.ProjectDossier.FileAlreadyAttached);
                        CheckFileRole(b.Status != ProjectDocumentStatus.DRAFT, r.FileRole);
                        b.Files.Add(new() { ProjectId = s.Project.Id, File = file, FileAttachmentId = file.Id, FileRole = r.FileRole, Caption = Text(r.Caption), AttachedAt = Now, AttachedByUserId = actor });
                    }
                    break;
                default: throw Invalid(MessageConstants.ProjectDossier.DocumentKindInvalid);
            }
            return new(file.Id, 0, r.Remove ? "DETACHED" : "ATTACHED");
        }, ct);

    private static void CheckFileRole(bool locked, ProjectDocumentFileRole role)
    {
        if (locked && role == ProjectDocumentFileRole.DRAFT) throw Conflict(MessageConstants.ProjectDossier.LockedDocumentFileRoleInvalid);
    }
}
