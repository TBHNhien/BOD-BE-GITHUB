using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.CreateCrmLead;

public class CreateCrmLeadCommand : IRequest<AppResponse<CrmLeadCreatedResponse>>
{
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
    public ulong? OwnerUserId { get; set; }
    public ulong? PartnerId { get; set; }
    public ulong? ProvinceId { get; set; }
    /// <summary>Optional custom creation timestamp (defaults to current time when omitted).</summary>
    public DateTime? CreatedAt { get; set; }
    public string? Notes { get; set => field = TrimOptional(value); }
    public bool AllowDuplicate { get; set; }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
