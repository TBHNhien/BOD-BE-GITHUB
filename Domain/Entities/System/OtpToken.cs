using Domain.Entities.Base;
using Domain.Enums;

namespace Domain.Entities.System;

public class OtpToken : ModificationAuditedEntity
{
    public required string Code { get; set; }
    public OtpTokenTypeEnum OtpTokenType { get; set; } = OtpTokenTypeEnum.VerifyEmail;
    public DateTime ExpiredAt { get; set; }
    public ulong VerifyAccountId { get; set; }
    public ApplicationUser? VerifyAccount { get; set; }
    public bool IsExpired => DateTime.UtcNow >= ExpiredAt;

    public bool IsWithinCooldown(int cooldownSeconds)
    {
        return CreatedAt.HasValue &&
               (DateTime.UtcNow - CreatedAt.Value).TotalSeconds < cooldownSeconds;
    }

    public ApplicationUser? Creator { get; set; }
    public ApplicationUser? LastModifier { get; set; }
}