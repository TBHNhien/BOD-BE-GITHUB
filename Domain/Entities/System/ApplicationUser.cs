using Domain.Entities.Base;
using Domain.Enums;
using Microsoft.AspNetCore.Identity;

namespace Domain.Entities.System;

[Serializable]
public class ApplicationUser : IdentityUser<ulong>, IModificationAuditedEntity, IDeletionAuditedEntity
{
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public bool IsActive { get; set; } = true;

    public string FullName
    {
        get
        {
            var fullName = $"{LastName} {FirstName}";
            if (string.IsNullOrWhiteSpace(fullName)) fullName = UserName ?? Email ?? string.Empty;

            return fullName.Trim();
        }
    }

    public string? NickName { get; set; }
    public string? Address { get; set; }
    public DateTime? Birthday { get; set; }
    public string? Cccd { get; set; }
    public MaritalStatusEnum MaritalStatus { get; set; } = MaritalStatusEnum.Unspecified;
    public string? SelfIntroduction { get; set; }
    public GenderEnum Gender { get; set; } = GenderEnum.Unknown;
    public SalutationEnum? Salutation { get; set; }
    public string? FirebaseAccountUid { get; set; }
    public UserStatusEnum Status { get; set; } = UserStatusEnum.NotVerified;
    public ulong? AvatarId { get; set; }
    public string? AvatarETag { get; set; }
    public string? EntraOid { get; set; }

    public FileAttachment? Avatar { get; set; }

    public IList<OtpToken> OtpTokens { get; set; } = [];
    public IList<UserGroupMember> UserGroupMembers { get; set; } = [];
    public virtual IList<ApplicationUserRole> UserRoles { get; set; } = [];

    public ApplicationUser? Creator { get; set; }
    public ApplicationUser? LastModifier { get; set; }
    public ulong? CreatorId { get; set; }
    public DateTime? CreatedAt { get; set; }
    public ulong? LastModifierId { get; set; }
    public DateTime? LastModifiedAt { get; set; }

    public bool IsDeleted => DeletedAt != null;
    public ulong? DeleterId { get; set; }
    public DateTime? DeletedAt { get; set; }

    public DateTime? LastLogin { get; set; }
    public ulong? ManagerId { get; set; }
    public virtual ApplicationUser? Manager { get; set; }
}
