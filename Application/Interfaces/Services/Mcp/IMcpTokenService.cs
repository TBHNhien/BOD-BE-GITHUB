using Domain.Enums;

namespace Application.Interfaces.Services.Mcp;

public interface IMcpTokenService
{
    string CreateMcpAccessToken(
        ulong userId,
        IReadOnlyCollection<ulong> roleIds,
        bool isSuperAdministrator,
        DocumentAccessLevel maxAccessLevel,
        TimeSpan? lifetime = null);

    McpTokenPrincipal? ValidateMcpAccessToken(string token);

    string CreateFileDownloadToken(
        ulong userId,
        string source,
        ulong documentId,
        TimeSpan? lifetime = null);

    McpFileDownloadTicket? ValidateFileDownloadToken(string token);
}

public sealed record McpTokenPrincipal(
    ulong UserId,
    bool IsSuperAdministrator,
    DocumentAccessLevel MaxAccessLevel);

public sealed record McpFileDownloadTicket(
    ulong UserId,
    string Source,
    ulong DocumentId,
    DateTimeOffset ExpiresAt);
