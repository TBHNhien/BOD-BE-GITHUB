namespace Application.Handlers.AiChat.DTOs;

public record AiChatExchangeResponse(ulong Id, string Message, string Reply, DateTime CreatedAt);
