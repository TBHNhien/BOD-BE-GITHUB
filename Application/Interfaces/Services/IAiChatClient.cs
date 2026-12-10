using System.Net;

namespace Application.Interfaces.Services;

public interface IAiChatClient
{
    Task<AiChatResult> SendAsync(string message, CancellationToken cancellationToken);
}

public record AiChatResult(string? Reply, HttpStatusCode StatusCode);
