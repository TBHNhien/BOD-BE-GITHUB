using Application.Common.Constants;
using Application.Common.Models;
using Domain.Enums;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Handlers.Users.Commands.CreateUserCommand;

public class CreateUserCommand : IRequest<AppResponse>
{
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? Username { get; set; }
    public string? Password { get; set; }
    public string? ConfirmPassword { get; set;  }
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? Email { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? PhoneNumber { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? FirstName { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? LastName { get; set; }
    public SalutationEnum? Salutation { get; set; }
    public bool Status { get; set; } = true;
    public List<ulong>? RoleIds { get; set; }
    public ulong? AvatarId { get; set; }
}
