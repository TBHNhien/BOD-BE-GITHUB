using Domain.Entities.Business;

namespace Application.Interfaces.Repositories.Business;

public interface IDocumentFolderRepository : IBaseRepository<DocumentFolder>
{
    Task<bool> CodeExistsAsync(string code, CancellationToken cancellationToken = default);
    Task<List<DocumentFolder>> GetAllOrderedAsync(CancellationToken cancellationToken = default);
    Task<List<DocumentFolder>> GetTrackedSharePointFoldersAsync(CancellationToken cancellationToken = default);
    void Detach(DocumentFolder entity);
    Task<bool> HasChildFoldersAsync(ulong folderId, CancellationToken cancellationToken = default);
    Task<bool> HasDocumentsAsync(ulong folderId, CancellationToken cancellationToken = default);
}
