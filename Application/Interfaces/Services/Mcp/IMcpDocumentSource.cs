using Domain.Enums;

namespace Application.Interfaces.Services.Mcp;

public interface IMcpDocumentSource
{
    string SourceKey { get; }

    bool CanAccess(McpCallerPermissions caller);

    Task<List<McpDocumentSummary>> ListAsync(
        McpCallerPermissions caller,
        McpDocumentListFilter filter,
        CancellationToken cancellationToken);

    Task<McpDocumentFileMetadata?> GetFileMetadataAsync(
        McpCallerPermissions caller,
        ulong documentId,
        CancellationToken cancellationToken);

    Task<McpDocumentStreamResult?> OpenFileStreamAsync(
        ulong documentId,
        CancellationToken cancellationToken);
}

public sealed record McpCallerPermissions(
    ulong UserId,
    bool IsSuperAdministrator,
    DocumentAccessLevel MaxAccessLevel,
    IReadOnlySet<string> Policies)
{
    public bool Has(string permission) =>
        IsSuperAdministrator || Policies.Contains(permission);
}

public sealed record McpDocumentListFilter(
    string? Search = null,
    string? Folder = null,
    string? FileType = null,
    int? Year = null,
    ulong? ProjectId = null,
    int Limit = 20);

public sealed record McpDocumentSummary(
    string Source,
    ulong DocumentId,
    string Title,
    string? Summary,
    string FolderPath,
    string FileName,
    string FileType,
    string ContentType,
    long SizeBytes,
    DateTime? UpdatedAt,
    Dictionary<string, object?>? Metadata = null);

public sealed record McpDocumentFileMetadata(
    string Source,
    ulong DocumentId,
    string FileName,
    string ContentType,
    long SizeBytes);

public sealed record McpDocumentStreamResult(
    Stream Stream,
    string FileName,
    string ContentType,
    long SizeBytes);
