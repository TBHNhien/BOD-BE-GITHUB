using Application.Common.Constants;
using Application.Common.Models;
using Domain.Enums;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Handlers.Users.Commands.UpdateCurrentUserProfile;

public class UpdateCurrentUserProfileCommand : IRequest<AppResponse>
{
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? PhoneNumber { get; set; }

    [MaxLength(256)]
    public string? FirstName { get; set; }

    [MaxLength(256)]
    public string? LastName { get; set; }

    [MaxLength(256)]
    public string? NickName { get; set; }

    public string? SelfIntroduction { get; set; }

    [MaxLength(256)]
    public string? Address { get; set; }

    public DateTime? Birthday { get; set; }

    [MaxLength(32)]
    public string? Cccd { get; set; }

    public GenderEnum? Gender { get; set; }

    public SalutationEnum? Salutation { get; set; }

    public MaritalStatusEnum? MaritalStatus { get; set; }

    public ulong? AvatarId { get; set; }
}
