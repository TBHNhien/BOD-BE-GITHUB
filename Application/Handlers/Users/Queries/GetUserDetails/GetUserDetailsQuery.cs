using Application.Common.Models;
using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Handlers.Users.Queries;

public class GetUserDetailsQuery : IRequest<AppResponse<UserDetailResponse>>
{
    public ulong Id { get; set; }
}

public class UserDetailResponse : ModificationAuditedEntity
{
    [JsonPropertyName("username")] public required string UserName { get; set; }
    public required string Email { get; set; }
    public string? PhoneNumber { get; set; }
    public string? FirstName { get; set; }
    public string? LastName { get; set; }
    public string? FullName { get; set; }
    public string? Address { get; set; }
    public GenderEnum Gender { get; set; }
    public SalutationEnum? Salutation { get; set; }
    public UserStatusEnum Status { get; set; }
    public StoreResponse? Store { get; set; }
    public FileAttachmentResponse? Avatar { get; set; }

    public IList<RoleResponse> UserRoles { get; set; } = [];
    public IList<GroupDetailResponse> UserGroupRoles { get; set; } = [];
    public IList<string> UserAllowedPolicyCodes { get; set; } = [];

    public DateTime? LastLogin { get; set; }
    public ulong? ManagerId { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<ApplicationUser, UserDetailResponse>()
           .Map(dest => dest.UserRoles, src =>
                src.UserRoles.Select(ur => new RoleResponse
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
                    .Select(ugm => new GroupDetailResponse
                    {
                        Name = ugm.UserGroup!.Name,
                        Description = ugm.UserGroup.Description,
                        IsActive = ugm.UserGroup.IsActive,

                        Roles = ugm.UserGroup.GroupRoles.Select(gr => new RoleResponse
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

public class RoleResponse
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
}

public class GroupDetailResponse
{
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public bool IsActive { get; set; }
    public IList<RoleResponse> Roles { get; set; } = [];
    public IList<string> AllowedPolicyCodes { get; set; } = [];
}

public class StoreResponse
{
    public ulong Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string Code { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string? PhoneNumber { get; set; }
}
