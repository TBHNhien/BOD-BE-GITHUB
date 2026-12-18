using System.Text.Json.Serialization;
using Application.Common.Models;
using Application.Handlers.CrmLeads.DTOs;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmLeads.Commands.ConvertCrmLead;

public class ConvertCrmLeadCommand : IRequest<AppResponse<ConvertCrmLeadResultDto>>
{
    [JsonIgnore] public ulong LeadId { get; set; }
    public string? OpportunityName { get; set => field = TrimOptional(value); }
    public ulong? PartnerId { get; set; }
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.NEW_BUSINESS;
    public decimal ExpectedValue { get; set; }
    public int? Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    /// <summary>Optional custom conversion timestamp (defaults to current time when omitted).</summary>
    public DateTime? ConvertedAt { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
