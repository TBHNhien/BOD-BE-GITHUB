using Microsoft.Extensions.Logging;

namespace Infrastructure.Services.Mcp;

internal static class McpDocumentSourceLogging
{
    /// <summary>Callers only see null when a file cannot be opened, so the reason is recorded here.</summary>
    public static void LogFileUnavailable(this ILogger logger, string source, ulong documentId, string reason) =>
        logger.LogWarning("Document file unavailable: Source={Source} DocumentId={DocumentId} Reason={Reason}",
            source, documentId, reason);
}
