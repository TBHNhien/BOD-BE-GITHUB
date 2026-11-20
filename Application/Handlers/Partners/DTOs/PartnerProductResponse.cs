namespace Application.Handlers.Partners.DTOs;

public record PartnerProductResponse(
    ulong ProductId, string ProductCode, string ProductName, string RelationType, string? Notes);
