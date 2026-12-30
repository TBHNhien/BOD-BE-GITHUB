namespace Application.Interfaces.Services.Mcp;

public interface IMcpTokenService
{
    string CreateMcpAccessToken(ulong userId, TimeSpan? lifetime = null);

    McpTokenPrincipal? ValidateMcpAccessToken(string token);

    string CreateFileDownloadToken(
        ulong userId,
        string source,
        ulong documentId,
        TimeSpan? lifetime = null);

    McpFileDownloadTicket? ValidateFileDownloadToken(string token);
}

/// <summary>Who the token is for. What they may read comes from <see cref="IMcpCallerResolver"/>.</summary>
public sealed record McpTokenPrincipal(ulong UserId);

public sealed record McpFileDownloadTicket(
    ulong UserId,
    string Source,
    ulong DocumentId,
    DateTimeOffset ExpiresAt);
