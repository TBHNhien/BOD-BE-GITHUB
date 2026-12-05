namespace Application.Handlers.Industries.DTOs;

public record IndustryLookupResponse(ulong Id, string Code, string Name, bool IsActive);
