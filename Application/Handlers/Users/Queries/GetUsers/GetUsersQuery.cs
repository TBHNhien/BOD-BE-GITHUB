using Application.Common.Models;
using Application.Interfaces.Paginate;
using Domain.Entities.Base;
using Domain.Entities.System;
using Domain.Enums;
using Mapster;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Handlers.Users.Queries;

public class GetUsersQuery : PaginationRequest, IRequest<AppResponse<IPaginate<UserReponse>>>
{
    public string? SearchTerm { get; set; }
    public ulong? RoleId { get; set; }
    public bool? Status { get; set; }
}

public class UserReponse : ModificationAuditedEntity
{
    [JsonPropertyName("username")] public required string UserName { get; set; }
    public required string Email { get; set; }
    public string? FullName { get; set; }
    public SalutationEnum? Salutation { get; set; }
    public UserStatusEnum Status { get; set; }
    public FileAttachmentResponse? Avatar { get; set; }
    public IList<RoleReponse> UserRoles { get; set; } = [];
    public string? RoleName => UserRoles
        .Where(role => !string.IsNullOrWhiteSpace(role.Name))
        .MinBy(role => role.Id)?.Name;
    public DateTime? LastLogin { get; set; }

    private class Mapping : IRegister
    {
        public void Register(TypeAdapterConfig config)
        {
            config.NewConfig<ApplicationUser, UserReponse>()
           .Map(dest => dest.UserRoles, src =>
               src.UserRoles.Select(ur => new RoleReponse
               {
                   Id = ur.RoleId,
                   Name = ur.Role != null ? ur.Role.Name ?? string.Empty : string.Empty,
                   NormalizedName = ur.Role != null ? ur.Role.NormalizedName ?? string.Empty : string.Empty
               }).ToList()
           );           
        }
    }
}

public class RoleReponse
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public string NormalizedName { get; set; } = string.Empty;
}
