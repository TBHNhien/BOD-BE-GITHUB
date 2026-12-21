using Application.Interfaces.Services.Mcp;

namespace Application.Interfaces.Services.AiChat;

/// <summary>Search over the company document library behind the assistant's search_knowledge tool, indexed by ContextHub.</summary>
public interface IAiKnowledgeService
{
    /// <summary>Sends new or changed documents to ContextHub and deletes the ones the AI may no longer read.</summary>
    Task<AiKnowledgeIndexRunResult> IndexPendingAsync(CancellationToken cancellationToken);

    /// <summary>Best passages for <paramref name="query"/> among the documents the caller may read.</summary>
    Task<AiKnowledgeSearchResult> SearchAsync(
        McpCallerPermissions caller,
        string query,
        string? folder,
        int limit,
        CancellationToken cancellationToken);
}

/// <param name="Sent">Documents ContextHub accepted.</param>
/// <param name="Indexed">Uploads that finished and can be searched.</param>
/// <param name="Failed">Documents that could not be read, sent or indexed.</param>
/// <param name="Removed">Documents deleted from ContextHub.</param>
public sealed record AiKnowledgeIndexRunResult(int Sent, int Indexed, int Failed, int Removed);

/// <param name="Mode">passage, title (only titles and summaries matched) or none.</param>
public sealed record AiKnowledgeSearchResult(string Mode, int IndexedDocuments, IReadOnlyList<AiKnowledgeHit> Hits, string? Note);

public sealed record AiKnowledgeHit(
    ulong DocumentId,
    string Title,
    string FolderPath,
    string FileName,
    string FileType,
    double Score,
    string Snippet,
    string? WebUrl);
