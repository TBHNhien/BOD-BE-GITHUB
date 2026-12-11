using MediatR;

namespace Application.Handlers.AiChat.Queries.GetAiChatImage;

public class GetAiChatImageQuery : IRequest<AiChatImageStreamResult?>
{
    public ulong ExchangeId { get; init; }
    public ulong ImageId { get; init; }
}

public sealed record AiChatImageStreamResult(Stream Stream, string FileName, string ContentType);
