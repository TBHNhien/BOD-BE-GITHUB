namespace Application.Handlers.Partners.DTOs;

public record PartnerContactResponse(
    ulong Id,
    ulong PartnerId,
    string Name,
    string? Title,
    string? Phone,
    string? Email,
    string? Notes,
    DateTime? CreatedAt,
    DateTime? UpdatedAt);
