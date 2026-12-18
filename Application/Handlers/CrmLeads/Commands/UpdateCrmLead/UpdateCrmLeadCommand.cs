using System.Text.Json.Serialization;
using Application.Common.Models;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.UpdateCrmLead;

public class UpdateCrmLeadCommand : IRequest<AppResponse>
{
    [JsonIgnore] public ulong Id { get; set; }
    public string? Name { get; set => field = TrimOptional(value); }
    public string CompanyName { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public string? ContactName { get; set => field = TrimOptional(value); }
    public string? Email { get; set => field = TrimOptional(value); }
    public string? Phone { get; set => field = TrimOptional(value); }
    public CrmLeadSource Source { get; set; } = CrmLeadSource.MANUAL;
    public string? NeedDescription { get; set => field = TrimOptional(value); }
    public ulong? IndustryId { get; set; }
    public List<ulong>? IndustryIds { get; set; }
    public CrmLeadPriority Priority { get; set; } = CrmLeadPriority.MEDIUM;
    public CrmLeadStatus Status { get; set; } = CrmLeadStatus.NEW;
    public ulong? OwnerUserId { get; set; }
    public ulong? PartnerId { get; set; }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
