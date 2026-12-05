namespace Application.Handlers.Partners.DTOs;

public record PartnerRelationshipSummaryResponse(ulong Id, string Code, string Name);

public record PartnerProductDetailResponse(
    ulong Id, string Code, string Name, string? PricingModel, string Status, string RelationType);

public record PartnerProjectDetailResponse(
    ulong Id, string Code, string Name, string Status, string RelationType);
