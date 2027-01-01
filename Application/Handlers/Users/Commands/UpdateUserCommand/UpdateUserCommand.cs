using Application.Common.Constants;
using Application.Common.Models;
using Domain.Enums;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Handlers.Users.Commands.UpdateUserCommand;

public class UpdateUserCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? PhoneNumber { get; set; }
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? FirstName { get; set; }
    [MaxLength(AppConstants.MaxCommonLength)]
    public string? LastName { get; set; }
    [MaxLength(256)]
    public string? Address { get; set; }
    public DateTime? Birthday { get; set; }
    [MaxLength(32)]
    public string? Cccd { get; set; }
    public GenderEnum? Gender { get; set; }
    public SalutationEnum? Salutation { get; set; }
    public MaritalStatusEnum? MaritalStatus { get; set; }
    public bool Status { get; set; } = true;
    public List<ulong>? RoleIds { get; set; }
    [JsonIgnore]
    public bool IsCurrentUser { get; set; }
    public ulong? AvatarId { get; set; }
}
