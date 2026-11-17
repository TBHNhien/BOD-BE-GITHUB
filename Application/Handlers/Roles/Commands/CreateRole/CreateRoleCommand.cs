using Application.Common.Constants;
using Application.Common.Models;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Handlers.Roles.Commands.CreateRole;

public class CreateRoleCommand : IRequest<AppResponse>
{
    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string Name { get; set => field = value.Trim(); }

    [Required]
    [MaxLength(AppConstants.MaxCommonLength)]
    public required string NameEn { get; set => field = value.Trim(); }

    [Required]
    [MaxLength(20)]
    public required string Code { get; set => field = value.Trim(); }

    [MaxLength(AppConstants.MaxUncommonLength)]
    public string? Description { get; set => field = value?.Trim(); }

    public List<ulong>? SelectedPolicyIds { get; set; }
}
