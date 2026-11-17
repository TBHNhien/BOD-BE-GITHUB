using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;
using Application.Common.Constants;
using Application.Common.Models;
using MediatR;

namespace Application.Handlers.Roles.Commands.UpdateRole;

public class UpdateRoleCommand : IRequest<AppResponse>
{
    [JsonIgnore]
    public ulong Id { get; set; }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? Name { get; set => field = value?.Trim(); }

    [MaxLength(AppConstants.MaxCommonLength)]
    public string? NameEn { get; set => field = value?.Trim(); }

    [MaxLength(AppConstants.MaxUncommonLength)]
    public string? Description { get; set => field = value?.Trim(); }

    public bool? IsActive { get; set; }

    public List<ulong>? SelectedPolicyIds { get; set; }
}
