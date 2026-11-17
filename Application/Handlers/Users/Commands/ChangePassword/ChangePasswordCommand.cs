using System.Text.Json.Serialization;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Users.Commands.ChangePassword;

public class ChangePasswordCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    public required string CurrentPassword { get; set; }
    public required string NewPassword { get; set; }

    [JsonIgnore]
    public bool IsCurrentUser { get; set; }
    public required string ConfirmPassword { get; set; }
    public required string RefreshToken { get; set; }
}