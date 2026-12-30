namespace Application.Interfaces.Services.Mcp;

public interface IMcpCallerResolver
{
    /// <summary>
    /// What the AI may read and do for this user, from the roles stored now and not from the ones in the login token.
    /// Null when the account is missing or disabled.
    /// </summary>
    Task<McpCallerPermissions?> ResolveAsync(ulong userId, CancellationToken cancellationToken = default);
}
