using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using System.Text.Json.Serialization;

namespace Application.Common.Models;

public class UserInfo : ModificationAuditedEntity
{
    [JsonPropertyName("username")] public required string UserName { get; set; }
    public required string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
    public SalutationEnum? Salutation { get; set; }
    public string? Address { get; set; }
    public DateTime? Birthday { get; set; }
    public GenderEnum Gender { get; set; }
    public UserStatusEnum Status { get; set; }
    public FileAttachmentResponse? Avatar { get; set; }

    [JsonIgnore]
    public IList<RoleInfo> UserRoles { get; set; } = [];
    public IList<RoleInfo> Roles { get; set; } = [];
    // The user group to which the group belongs, and the roles and permissions of that group.
    public IList<GroupInfo> UserGroupRoles { get; set; } = [];
    public IList<string> UserAllowedPolicyCodes { get; set; } = [];   

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<ApplicationUser, UserInfo>()
           .Map(dest => dest.UserRoles, src =>
                src.UserRoles.Select(ur => new RoleInfo
                {
                    Id = ur.RoleId,
                    Name = ur.Role != null ? ur.Role.Name ?? string.Empty : string.Empty,
                    NormalizedName = ur.Role != null ? ur.Role.NormalizedName ?? string.Empty : string.Empty
                }).ToList()
            )
           .Map(dest => dest.UserAllowedPolicyCodes, src =>
                src.UserRoles
                    .Where(ur => ur.Role != null)
                    .SelectMany(ur =>
                        ur.Role!.RolePolicies.Where(p => p.Policy != null).Select(p => p.Policy!.Code)
                    ).Distinct().ToList()
            )
           .Map(dest => dest.UserGroupRoles, src =>
                src.UserGroupMembers
                    .Where(ugm => ugm.UserGroup != null && ugm.UserGroup.IsActive)
                    .Select(ugm => new GroupInfo
                    {
                        Name = ugm.UserGroup!.Name,
                        Description = ugm.UserGroup.Description,
                        IsActive = ugm.UserGroup.IsActive,

                        Roles = ugm.UserGroup.GroupRoles.Select(gr => new RoleInfo
                        {
                            Id = gr.RoleId,
                            Name = gr.Role != null ? gr.Role.Name ?? string.Empty : string.Empty,
                            NormalizedName = gr.Role != null ? gr.Role.NormalizedName ?? string.Empty : string.Empty
                        }).Distinct().ToList(),
                        AllowedPolicyCodes = ugm.UserGroup.GroupRoles
                            .Where(ugr => ugr.Role != null)
                            .SelectMany(ugr => ugr.Role!.RolePolicies.Where(p => p.Policy != null).Select(p => p.Policy!.Code))
                            .Distinct()
                            .ToList()
                    })
                    .ToList()
            );
        }
    }
}

public class RoleInfo
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
}

public class GroupInfo
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public IList<RoleInfo> Roles { get; set; } = [];
    public IList<string> AllowedPolicyCodes { get; set; } = [];
}

