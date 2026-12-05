using Domain.Entities.Base;

namespace Domain.Entities.System;

public class Setting : ModificationAuditedEntity
{
    public required string WebsiteName { get; set; }
    public required string WebsiteOwner { get; set; }
    public string? WebsiteSlogan { get; set; }
    public string? Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? Address { get; set; }
    public string? Location { get; set; }
    public string? Facebook { get; set; }
    public string? Youtube { get; set; }
    public string? MetaKeywords { get; set; }
    public string? MetaDescription { get; set; }
    public string? HeaderTags { get; set; }
    public string? FooterTags { get; set; }
    public ulong? LogoId { get; set; }

    public FileAttachment? Logo { get; set; }

    public ApplicationUser? Creator { get; set; }
    public ApplicationUser? LastModifier { get; set; }
}