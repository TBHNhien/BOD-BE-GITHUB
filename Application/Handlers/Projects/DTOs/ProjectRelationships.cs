using Domain.Enums;

namespace Application.Handlers.Projects.DTOs;

public record ProjectProductResponse(ulong ProductId, string ProductCode, string ProductName, string RelationType);

public record ProjectSaasSubscriptionResponse(
    ulong Id, ulong? ProductId, string ProductName, string? SaasCategoryName, SaasPlanTier? PlanTier,
    DateOnly StartDate, DateOnly? EndDate, SaasSubscriptionStatus Status);

public record ProjectPartnerResponse(
    ulong PartnerId, string PartnerCode, string PartnerName, string RelationType, string? Notes);

public class ProjectProductLinkRequest
{
    public ulong ProductId { get; set; }
    public string RelationType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
}

public class ProjectPartnerLinkRequest
{
    public ulong PartnerId { get; set; }
    public string RelationType { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? Notes { get; set => field = string.IsNullOrWhiteSpace(value) ? null : value.Trim(); }
}
