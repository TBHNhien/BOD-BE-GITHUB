using System.Text.Json.Serialization;
using Application.Common.Models;
using Domain.Enums;
using MediatR;

namespace Application.Handlers.CrmOpportunities.Commands.UpdateCrmOpportunity;

public class UpdateCrmOpportunityCommand : IRequest<AppResponse>
{
    [JsonIgnore] public ulong Id { get; set; }
    public string Name { get; set => field = value?.Trim() ?? string.Empty; } = string.Empty;
    public ulong? PartnerId { get; set; }
    public string? NeedDescription { get; set => field = TrimOptional(value); }
    public CrmOpportunityType OpportunityType { get; set; } = CrmOpportunityType.NEW_BUSINESS;
    public decimal ExpectedValue { get; set; }
    public int Probability { get; set; }
    public DateOnly? ExpectedCloseDate { get; set; }
    public ulong? ProjectId { get; set; }
    public ulong? SaasSubscriptionId { get; set; }
    public ulong? OwnerUserId { get; set; }
    public string? Notes { get; set => field = TrimOptional(value); }

    private static string? TrimOptional(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
}
