using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using Application.Common.Configs;
using Application.Handlers.Documents.Helpers;
using Application.Interfaces.Services;
using Application.Interfaces.Services.AiChat;
using Application.Interfaces.Services.Mcp;
using Domain.Enums;
using Infrastructure.EntityFrameworkCore;
using Infrastructure.Services.Mcp;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Infrastructure.Services.AiChat;

/// <summary>
/// Search over the company document library (documents synced from SharePoint and uploads) for the assistant.
/// Reading a SharePoint file through get_document_file is a live Graph download and up to 60k characters per document:
/// too slow to match a customer's needs against the whole Solution Standards catalog in one chat turn. So ContextHub
/// keeps the passages and ranks them, and this service decides what goes there and who may see what comes back.
/// </summary>
/// <remarks>
/// A ContextHub API key carries no roles, so each access level is a ContextHub source of its own and a search names only
/// the sources the caller may read. Every hit is then looked up in the caller's live library (folder and document access
/// levels, AllowAiRead, IsActive): a copy that is out of date can be missing from an answer, never leak into one.
/// </remarks>
public sealed partial class AiKnowledgeService(
    MebiCoreDbContext db,
    IEnumerable<IMcpDocumentSource> documentSources,
    ISharePointDocumentClient sharePointClient,
    IContextHubClient contextHub,
    IDateTimeService dateTimeService,
    IOptions<AiKnowledgeConfig> options,
    ILogger<AiKnowledgeService> logger) : IAiKnowledgeService
{
    private const string CompanySourceKey = "company";
    private const int MaxSnippetChars = 1500;
    private const int MaxSearchTerms = 10;
    private const int TokensPerHit = 450;
    private const int HoursBetweenRetries = 6;

    private static readonly string[] RequiredScopes = ["context:query", "ingest:write"];
    private static readonly TimeSpan MaxUploadWait = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan UploadPollInterval = TimeSpan.FromSeconds(15);

    private static readonly HashSet<string> StopWords = new(StringComparer.OrdinalIgnoreCase)
    {
        "và", "của", "cho", "các", "những", "là", "có", "được", "với", "trong", "một", "này", "khi", "để", "về",
        "từ", "theo", "như", "đã", "sẽ", "cần", "the", "and", "for", "with", "from", "that", "this", "of", "to", "in"
    };

    private IMcpDocumentSource? CompanySource =>
        documentSources.FirstOrDefault(s => string.Equals(s.SourceKey, CompanySourceKey, StringComparison.OrdinalIgnoreCase));

    internal bool CanReadLibrary(McpCallerPermissions caller) => CompanySource?.CanAccess(caller) == true;

    internal bool CanSearchPassages => contextHub.IsConfigured;

    public async Task<AiKnowledgeIndexRunResult> IndexPendingAsync(CancellationToken cancellationToken)
    {
        var run = new IndexRun();
        if (!options.Value.IndexEnabled || !contextHub.IsConfigured || CompanySource is not { } source)
            return run.ToResult();

        try
        {
            var identity = await contextHub.GetIdentityAsync(cancellationToken);
            var missingScopes = RequiredScopes.Except(identity.Scopes).ToList();
            if (missingScopes.Count > 0)
            {
                logger.LogWarning("AI knowledge index skipped: the ContextHub key lacks {Scopes}", string.Join(", ", missingScopes));
                return run.ToResult();
            }

            await SettleUploadsAsync(run, cancellationToken);
            var documents = await LoadIndexDocumentsAsync(identity.OrganizationId, cancellationToken);
            await RemoveIneligibleAsync(documents, run, cancellationToken);
            await SendChangedAsync(source, documents, run, cancellationToken);
            await WaitForUploadsAsync(run, cancellationToken);
        }
        catch (ContextHubException ex)
        {
            logger.LogWarning("AI knowledge index stopped, the next run continues: {Reason}", ex.Message);
        }

        if (run.HasChanges)
        {
            logger.LogInformation(
                "AI knowledge index: {Sent} documents sent, {Indexed} indexed, {Failed} failed, {Removed} removed",
                run.Sent, run.Indexed, run.Failed, run.Removed);
        }

        return run.ToResult();
    }

    public async Task<AiKnowledgeSearchResult> SearchAsync(
        McpCallerPermissions caller,
        string query,
        string? folder,
        int limit,
        CancellationToken cancellationToken)
    {
        var library = await LoadLibraryAsync(caller, cancellationToken);
        if (library is null)
            return new AiKnowledgeSearchResult("none", 0, [], "Access denied: requires Ai.ReadCompanyDocument and Document.Read or Document.ReadAll.");

        var folderTerm = folder?.Trim();
        var documents = string.IsNullOrEmpty(folderTerm)
            ? library.Documents
            : library.Documents.Where(d => library.FolderPath(d.FolderId).Contains(folderTerm, StringComparison.OrdinalIgnoreCase)).ToList();
        if (documents.Count == 0)
            return new AiKnowledgeSearchResult("none", 0, [], "No document you may read is in this folder.");

        limit = Math.Clamp(limit, 1, 12);
        var byIndexId = documents.Where(d => d.IndexId is not null).ToDictionary(d => d.IndexId!);
        var unavailable = false;

        if (contextHub.IsConfigured && byIndexId.Count > 0)
        {
            // ContextHub cannot filter by folder: name it in the task, ask for more, and keep the hits inside it.
            var wanted = string.IsNullOrEmpty(folderTerm) ? limit * 2 : limit * 4;
            try
            {
                var passages = await contextHub.SearchAsync(
                    string.IsNullOrEmpty(folderTerm) ? query : $"{query} ({folderTerm})",
                    byIndexId.Values.Select(d => SourceFor(d.RequiredLevel)).Distinct().ToList(),
                    wanted,
                    wanted * TokensPerHit,
                    cancellationToken);
                var picked = passages.Where(p => byIndexId.ContainsKey(p.DocumentId)).Take(limit).ToList();
                if (picked.Count > 0)
                {
                    return new AiKnowledgeSearchResult(
                        "passage",
                        byIndexId.Count,
                        picked.Select(p => ToHit(library, byIndexId[p.DocumentId], p.Score, p.Text)).ToList(),
                        picked.Any(p => p.Redacted)
                            ? "Contact details marked [REDACTED] were hidden from these passages. Read the document with get_document_file if they are needed."
                            : null);
                }
            }
            catch (ContextHubException ex)
            {
                logger.LogWarning("AI knowledge search fell back to titles: {Reason}", ex.Message);
                unavailable = true;
            }
        }

        var terms = SearchTerms(query);
        var titleHits = documents
            .Select(d => (Document: d, Score: TitleScore(terms, d)))
            .Where(x => x.Score > 0)
            .OrderByDescending(x => x.Score)
            .Take(limit)
            .Select(x => ToHit(library, x.Document, x.Score, x.Document.Summary ?? string.Empty))
            .ToList();

        string note;
        if (unavailable)
            note = "Searching inside documents is unavailable right now, so only titles and summaries were matched. Read a document with get_document_file.";
        else if (titleHits.Count == 0)
            note = "Nothing matched. Try other words, or browse get_solution_catalog.";
        else if (byIndexId.Count == 0)
            note = "These documents are not indexed yet, so only titles and summaries were matched. Read one with get_document_file.";
        else
            note = "No passage matched; these documents match by title or summary. Read one with get_document_file.";
        return new AiKnowledgeSearchResult("title", byIndexId.Count, titleHits, note);
    }

    /// <summary>Folders and documents of the company library the caller may read, or null without access.</summary>
    internal async Task<CompanyLibrary?> LoadLibraryAsync(McpCallerPermissions caller, CancellationToken cancellationToken)
    {
        if (!CanReadLibrary(caller))
            return null;

        var allFolders = await db.DocumentFolders.AsNoTracking()
            .OrderBy(f => f.SortOrder).ThenBy(f => f.Name)
            .ToListAsync(cancellationToken);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(allFolders);
        var accessibleFolderIds = DocumentAccessHelper.GetAccessibleFolderIds(
            allFolders, caller.MaxAccessLevel, activeOnly: true);
        var paths = CompanyMcpDocumentSource.BuildFolderPaths(allFolders, allFolders.ToDictionary(f => f.Id));

        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        var folders = allFolders
            .Where(f => accessibleFolderIds.Contains(f.Id)
                && (isSharePointEnabled || f.Source != DocumentSource.SHAREPOINT))
            .Select(f => new LibraryFolder(f.Id, f.ParentId, f.Name, f.Description, paths.GetValueOrDefault(f.Id, f.Name)))
            .ToList();
        if (folders.Count == 0)
            return new CompanyLibrary(folders, []);

        var folderIds = folders.Select(f => f.Id).ToList();
        var allowedLevels = caller.MaxAccessLevel.GetAllowedLevels();
        var rows = await db.CompanyDocuments.AsNoTracking()
            .Where(d => d.IsActive
                && d.AllowAiRead
                && (isSharePointEnabled || d.Source != DocumentSource.SHAREPOINT)
                && folderIds.Contains(d.FolderId)
                && allowedLevels.Contains(d.AccessLevel))
            .OrderBy(d => d.SortOrder).ThenBy(d => d.Title)
            .Select(d => new
            {
                d.Id,
                d.FolderId,
                d.Title,
                d.Summary,
                d.FileName,
                d.FileType,
                d.FileSize,
                d.ExternalWebUrl,
                UpdatedAt = d.ExternalLastModifiedAt ?? d.LastModifiedAt ?? d.CreatedAt,
                d.AccessLevel,
                d.AiIndexDocumentId
            })
            .ToListAsync(cancellationToken);

        return new CompanyLibrary(folders, rows
            .Select(d => new LibraryDocument(
                d.Id,
                d.FolderId,
                d.Title,
                d.Summary,
                d.FileName,
                d.FileType,
                d.FileSize,
                d.ExternalWebUrl,
                d.UpdatedAt,
                RequiredLevel(effectiveLevels, d.FolderId, d.AccessLevel),
                d.AiIndexDocumentId))
            .ToList());
    }

    /// <summary>Every document the AI may read, and every one ContextHub still holds something of.</summary>
    private async Task<List<IndexDocument>> LoadIndexDocumentsAsync(string organizationId, CancellationToken cancellationToken)
    {
        var isSharePointEnabled = await sharePointClient.IsUserEnabledAsync(cancellationToken);
        var folders = await db.DocumentFolders.AsNoTracking().ToListAsync(cancellationToken);
        var foldersById = folders.ToDictionary(f => f.Id);
        var effectiveLevels = DocumentAccessHelper.ComputeEffectiveLevels(folders);
        var activeFolderIds = DocumentAccessHelper.GetAccessibleFolderIds(
            folders, DocumentAccessLevel.SUPER_ADMIN, activeOnly: true);
        if (!isSharePointEnabled)
            activeFolderIds.RemoveWhere(id => foldersById[id].Source == DocumentSource.SHAREPOINT);
        var paths = CompanyMcpDocumentSource.BuildFolderPaths(folders, foldersById);

        var rows = await db.CompanyDocuments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => (d.IsActive && d.AllowAiRead && d.DeletedAt == null && (isSharePointEnabled || d.Source != DocumentSource.SHAREPOINT))
                || d.AiIndexedVersion != null || d.AiIndexDocumentId != null)
            .Select(d => new
            {
                d.Id,
                d.FolderId,
                d.Title,
                d.FileName,
                d.ContentType,
                d.FileSize,
                d.ExternalETag,
                d.ExternalLastModifiedAt,
                d.FileAttachmentId,
                d.AccessLevel,
                MayRead = d.IsActive && d.AllowAiRead && d.DeletedAt == null && (isSharePointEnabled || d.Source != DocumentSource.SHAREPOINT),
                UpdatedAt = d.ExternalLastModifiedAt ?? d.LastModifiedAt ?? d.CreatedAt,
                d.AiIndexedVersion,
                d.AiIndexDocumentId,
                d.AiIndexJobId
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(d =>
            {
                var source = SourceFor(RequiredLevel(effectiveLevels, d.FolderId, d.AccessLevel));
                var path = paths.GetValueOrDefault(d.FolderId, string.Empty);
                var content = string.Join('\n',
                    organizationId, d.Title, path, d.FileName, d.ExternalETag, $"{d.ExternalLastModifiedAt:O}", d.FileAttachmentId, d.FileSize);
                return new IndexDocument(
                    d.Id,
                    d.Title,
                    path,
                    d.UpdatedAt,
                    source,
                    $"{source}|{Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content)))}",
                    d.MayRead && activeFolderIds.Contains(d.FolderId) && DocumentContentExtractor.CanIndex(d.FileName, d.ContentType),
                    d.AiIndexedVersion,
                    d.AiIndexDocumentId,
                    d.AiIndexJobId);
            })
            .ToList();
    }

    private async Task RemoveIneligibleAsync(List<IndexDocument> documents, IndexRun run, CancellationToken cancellationToken)
    {
        // An upload still being indexed would bring the document back: it is removed once its job has settled.
        foreach (var document in documents.Where(d => !d.Eligible && d.JobId is null))
        {
            if (document.IndexId is not null)
            {
                await contextHub.DeleteDocumentAsync(document.IndexId, cancellationToken);
                run.Removed++;
            }

            await SaveStateAsync(document.Id, null, null, null, cancellationToken);
        }
    }

    private async Task SendChangedAsync(
        IMcpDocumentSource source,
        List<IndexDocument> documents,
        IndexRun run,
        CancellationToken cancellationToken)
    {
        var now = dateTimeService.UtcNow;
        var retryMark = $"|failed {now:yyyy-MM-dd}/{now.Hour / HoursBetweenRetries}";
        var changed = documents
            .Where(d => d.Eligible && d.JobId is null && d.SavedVersion != d.Version && d.SavedVersion != d.Version + retryMark)
            .OrderByDescending(d => d.UpdatedAt)
            .Take(Math.Max(1, options.Value.MaxDocumentsPerRun))
            .ToList();

        foreach (var document in changed)
        {
            var indexId = document.IndexId;
            if (indexId is not null && document.SavedVersion?.StartsWith($"{document.Source}|", StringComparison.Ordinal) != true)
            {
                // Its access level changed: the copy under the old level goes first, whatever happens to the new one.
                await contextHub.DeleteDocumentAsync(indexId, cancellationToken);
                indexId = null;
                await SaveStateAsync(document.Id, null, null, null, cancellationToken);
            }

            var job = await TrySendAsync(source, document, cancellationToken);
            if (job is null)
                run.Failed++;
            else
                run.Sent++;
            await SaveStateAsync(document.Id, job is null ? document.Version + retryMark : document.Version, indexId, job?.Id, cancellationToken);
        }
    }

    /// <summary>The upload job, or null when this document cannot be read or was refused.</summary>
    private async Task<ContextHubJob?> TrySendAsync(IMcpDocumentSource source, IndexDocument document, CancellationToken cancellationToken)
    {
        try
        {
            var opened = await source.OpenFileStreamAsync(document.Id, cancellationToken);
            if (opened is null)
            {
                logger.LogWarning("AI knowledge index could not open the file of document {DocumentId}", document.Id);
                return null;
            }

            await using var stream = opened.Stream;
            var (file, text) = await DocumentContentExtractor.ReadForIndexAsync(
                stream, opened.FileName, opened.ContentType, opened.SizeBytes, cancellationToken);
            if (file is null && string.IsNullOrWhiteSpace(text))
            {
                logger.LogWarning("AI knowledge index found no text in document {DocumentId}", document.Id);
                return null;
            }

            return await contextHub.PutDocumentAsync(
                new ContextHubDocument(
                    document.Source,
                    $"company-document-{document.Id}",
                    document.Title,
                    file,
                    text,
                    opened.FileName,
                    opened.ContentType,
                    document.UpdatedAt,
                    new Dictionary<string, string> { ["path"] = document.FolderPath, ["file"] = opened.FileName }),
                cancellationToken);
        }
        catch (Exception ex) when (!cancellationToken.IsCancellationRequested && ex is not ContextHubException { DocumentRejected: false })
        {
            logger.LogWarning(ex, "AI knowledge index could not send document {DocumentId}", document.Id);
            return null;
        }
    }

    private async Task WaitForUploadsAsync(IndexRun run, CancellationToken cancellationToken)
    {
        var deadline = DateTime.UtcNow + MaxUploadWait;
        while (await SettleUploadsAsync(run, cancellationToken) > 0 && DateTime.UtcNow < deadline)
            await Task.Delay(UploadPollInterval, cancellationToken);
    }

    /// <summary>Records the uploads ContextHub has finished with; returns how many are still being indexed.</summary>
    private async Task<int> SettleUploadsAsync(IndexRun run, CancellationToken cancellationToken)
    {
        var uploads = await db.CompanyDocuments.IgnoreQueryFilters().AsNoTracking()
            .Where(d => d.AiIndexJobId != null)
            .Select(d => new { d.Id, d.AiIndexedVersion, d.AiIndexDocumentId, JobId = d.AiIndexJobId! })
            .ToListAsync(cancellationToken);

        var running = 0;
        foreach (var upload in uploads)
        {
            var job = await contextHub.GetJobAsync(upload.JobId, cancellationToken);
            switch (job?.State)
            {
                case "succeeded" when job.DocumentId is not null:
                    run.Indexed++;
                    await SaveStateAsync(upload.Id, upload.AiIndexedVersion, job.DocumentId, null, cancellationToken);
                    break;
                case "queued" or "running" or "held":
                    running++;
                    break;
                case null:
                    // ContextHub no longer knows the job: send the document again.
                    await SaveStateAsync(upload.Id, null, upload.AiIndexDocumentId, null, cancellationToken);
                    break;
                default:
                    run.Failed++;
                    logger.LogWarning("ContextHub could not index document {DocumentId}: {Error}", upload.Id, job.Error ?? job.State);
                    var now = dateTimeService.UtcNow;
                    await SaveStateAsync(
                        upload.Id,
                        $"{upload.AiIndexedVersion}|failed {now:yyyy-MM-dd}/{now.Hour / HoursBetweenRetries}",
                        upload.AiIndexDocumentId,
                        null,
                        cancellationToken);
                    break;
            }
        }

        return running;
    }

    /// <summary>ExecuteUpdate on purpose: index bookkeeping must not touch LastModifiedAt or write an audit entry.</summary>
    private Task<int> SaveStateAsync(ulong documentId, string? version, string? indexId, string? jobId, CancellationToken cancellationToken) =>
        db.CompanyDocuments.IgnoreQueryFilters()
            .Where(d => d.Id == documentId)
            .ExecuteUpdateAsync(s => s
                .SetProperty(d => d.AiIndexedVersion, version)
                .SetProperty(d => d.AiIndexDocumentId, indexId)
                .SetProperty(d => d.AiIndexJobId, jobId), cancellationToken);

    private static DocumentAccessLevel RequiredLevel(
        Dictionary<ulong, DocumentAccessLevel> effectiveLevels,
        ulong folderId,
        DocumentAccessLevel documentLevel)
    {
        var folderLevel = effectiveLevels.GetValueOrDefault(folderId, DocumentAccessLevel.ALL);
        return (int)folderLevel > (int)documentLevel ? folderLevel : documentLevel;
    }

    private static string SourceFor(DocumentAccessLevel level) => level switch
    {
        DocumentAccessLevel.ALL => "bod-all",
        DocumentAccessLevel.MANAGER => "bod-manager",
        DocumentAccessLevel.ADMIN => "bod-admin",
        _ => "bod-super-admin"
    };

    private static AiKnowledgeHit ToHit(CompanyLibrary library, LibraryDocument document, double score, string text) => new(
        document.Id,
        document.Title,
        library.FolderPath(document.FolderId),
        document.FileName,
        document.FileType,
        score,
        text.Length > MaxSnippetChars ? text[..MaxSnippetChars] + "…" : text,
        document.WebUrl);

    private static List<string> SearchTerms(string query) =>
        WordRegex().Matches(query)
            .Select(m => m.Value.ToLowerInvariant())
            .Where(w => w.Length >= 2 && !StopWords.Contains(w))
            .Distinct()
            .Take(MaxSearchTerms)
            .ToList();

    private static double TitleScore(IReadOnlyList<string> terms, LibraryDocument document) => terms.Sum(term =>
        (document.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ? 2 : 0) +
        (document.FileName.Contains(term, StringComparison.OrdinalIgnoreCase) ||
         document.Summary?.Contains(term, StringComparison.OrdinalIgnoreCase) == true ? 1 : 0));

    [GeneratedRegex(@"[\p{L}\p{N}]+")]
    private static partial Regex WordRegex();

    /// <param name="Version">Access-level source and a hash of what is sent; a different one is sent again.</param>
    /// <param name="SavedVersion">The version last sent, marked when it failed.</param>
    private sealed record IndexDocument(
        ulong Id,
        string Title,
        string FolderPath,
        DateTime? UpdatedAt,
        string Source,
        string Version,
        bool Eligible,
        string? SavedVersion,
        string? IndexId,
        string? JobId);

    private sealed class IndexRun
    {
        public int Sent;
        public int Indexed;
        public int Failed;
        public int Removed;

        public bool HasChanges => Sent + Indexed + Failed + Removed > 0;

        public AiKnowledgeIndexRunResult ToResult() => new(Sent, Indexed, Failed, Removed);
    }
}

internal sealed record LibraryFolder(ulong Id, ulong? ParentId, string Name, string? Description, string Path);

/// <param name="RequiredLevel">The stricter of the document's own level and its folder's.</param>
/// <param name="IndexId">Its ContextHub id, or null while its content cannot be searched.</param>
internal sealed record LibraryDocument(
    ulong Id,
    ulong FolderId,
    string Title,
    string? Summary,
    string FileName,
    string FileType,
    long SizeBytes,
    string? WebUrl,
    DateTime? UpdatedAt,
    DocumentAccessLevel RequiredLevel,
    string? IndexId);

internal sealed class CompanyLibrary(IReadOnlyList<LibraryFolder> folders, IReadOnlyList<LibraryDocument> documents)
{
    private readonly Dictionary<ulong, LibraryFolder> _foldersById = folders.ToDictionary(f => f.Id);

    public IReadOnlyList<LibraryFolder> Folders => folders;
    public IReadOnlyList<LibraryDocument> Documents => documents;

    public string FolderPath(ulong folderId) =>
        _foldersById.TryGetValue(folderId, out var folder) ? folder.Path : string.Empty;
}
