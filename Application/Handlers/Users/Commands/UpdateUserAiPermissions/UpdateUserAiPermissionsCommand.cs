using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.Users.DTOs;
using MediatR;

namespace Application.Handlers.Users.Commands.UpdateUserAiPermissions;

public sealed class UpdateUserAiPermissionsCommand : IRequest<AppResponse<UserAiPermissionsResponse>>
{
    [JsonIgnore]
    public ulong UserId { get; set; }

    public List<string> PermissionCodes { get; set; } = [];
}
