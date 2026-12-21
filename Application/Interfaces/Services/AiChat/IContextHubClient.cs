namespace Application.Interfaces.Services.AiChat;

/// <summary>ContextHub API calls the knowledge index needs. Every failure is a <see cref="ContextHubException"/>.</summary>
public interface IContextHubClient
{
    bool IsConfigured { get; }

    Task<ContextHubIdentity> GetIdentityAsync(CancellationToken cancellationToken);

    /// <summary>Creates or replaces a document by (source, external id). Indexing runs behind the returned job.</summary>
    Task<ContextHubJob> PutDocumentAsync(ContextHubDocument document, CancellationToken cancellationToken);

    /// <summary>Null when ContextHub does not know the job.</summary>
    Task<ContextHubJob?> GetJobAsync(string jobId, CancellationToken cancellationToken);

    /// <summary>Deletes a document; one that is already gone counts as deleted.</summary>
    Task DeleteDocumentAsync(string documentId, CancellationToken cancellationToken);

    /// <summary>Best passages for a task, searched only in <paramref name="sources"/>.</summary>
    Task<IReadOnlyList<ContextHubPassage>> SearchAsync(
        string task,
        IReadOnlyCollection<string> sources,
        int limit,
        int tokenBudget,
        CancellationToken cancellationToken);
}

public sealed record ContextHubIdentity(string OrganizationId, IReadOnlyList<string> Scopes);

/// <param name="File">The file for ContextHub's own extractors; null when <paramref name="Text"/> is sent instead.</param>
/// <param name="SearchFields">Values copied onto every passage, so a query naming one finds the document.</param>
public sealed record ContextHubDocument(
    string Source,
    string ExternalId,
    string Title,
    byte[]? File,
    string? Text,
    string FileName,
    string? ContentType,
    DateTime? UpdatedAt,
    IReadOnlyDictionary<string, string> SearchFields);

/// <param name="State">held, queued, running, succeeded, failed or cancelled.</param>
public sealed record ContextHubJob(string Id, string State, string? DocumentId, string? Error);

public sealed record ContextHubPassage(string DocumentId, string Text, double Score, bool Redacted);

/// <param name="documentRejected">
/// True when ContextHub refused this one request; false when it cannot serve any (unreachable, bad key, over quota).
/// </param>
public sealed class ContextHubException(string message, bool documentRejected, Exception? innerException = null)
    : Exception(message, innerException)
{
    public bool DocumentRejected { get; } = documentRejected;
}
