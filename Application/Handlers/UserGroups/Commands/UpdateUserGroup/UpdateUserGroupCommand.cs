using System.ComponentModel.DataAnnotations;
using Application.Common.Constants;
using Application.Common.Models;
using Application.Interfaces.Repositories.System;
using Domain.Entities.System;
using Mapster;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Handlers.UserGroups.Commands.UpdateUserGroup;

public class UpdateUserGroupCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string Name { get; set; }

    [MaxLength(AppConstants.MaxUncommonLength)]
    public string? Description { get; set; }

    [Required]
    public required List<ulong> UserIds { get; set; }

    [Required]
    public required List<ulong> RoleIds { get; set; }
}

