using Application.Handlers.Projects.DTOs;
using Domain.Entities.Business;
using Domain.Entities.System;

namespace Application.Interfaces.Repositories.Business;

public interface IProjectDossierRepository
{
    Task<ProjectDossierState?> LoadAsync(ulong projectId, bool tracked, CancellationToken ct);
    Task<bool> NumberExistsAsync(ProjectDocumentKind kind, ulong projectId, string number, ulong? exceptId, CancellationToken ct);
    Task<bool> UserExistsAsync(ulong userId, CancellationToken ct);
    Task<int> NextAddendumOrderAsync(ulong projectId, CancellationToken ct);
    Task<string> NextSowNumberAsync(ulong projectId, CancellationToken ct);
    Task<int> NextSowVersionNumberAsync(ulong sowId, CancellationToken ct);
    Task<FileAttachment?> GetFileAsync(ulong projectId, ulong fileId, CancellationToken ct);
    void AddAddendum(ProjectContractAddendum item);
    void AddSow(ProjectSow item);
    void AddVersion(ProjectSowVersion item);
    void AddAcceptance(ProjectAcceptance item);
    void DeleteAddendum(ProjectContractAddendum item);
    void DeleteSow(ProjectSow item);
    void DeleteVersion(ProjectSowVersion item);
    void DeleteAcceptance(ProjectAcceptance item);
    void RemoveAddendumPhase(ProjectContractAddendumPhase item);
    void RemoveSowPhase(ProjectSowVersionPhase item);
    void RemoveAcceptancePhase(ProjectAcceptancePhase item);
    void RemoveAcceptancePhaseSow(ProjectAcceptancePhaseSow item);
    void RemoveAcceptanceAddendum(ProjectAcceptanceAddendum item);
    void RemoveContractFile(ProjectContractFile item);
    void RemoveAddendumFile(ProjectAddendumFile item);
    void RemoveSowFile(ProjectSowVersionFile item);
    void RemoveAcceptanceFile(ProjectAcceptanceFile item);
    Task SaveAsync(CancellationToken ct);
}
